using Kidz2Learn.Model;
using Kidz2Learn.Model.Lesen;
using Kidz2Learn.Model.Tasks;
using Kidz2Learn.Pages.SilbenChallenge;
using Kidz2Learn.Services;
using Microsoft.AspNetCore.Components;
using Tavenem.Blazor.IndexedDB;

namespace Kidz2Learn.Components.TaskViews;

/// <summary>
///     "wort-memory" view (<see cref="WortMemory" />): face-down cards with look-alike nonsense
///     words. The child turns two, both words show large on top, and it says "Gleich" or
///     "Verschieden". A pair rightly judged "Gleich" leaves the board and stays on top until the
///     next card is turned; after any other verdict both cards turn back and the top clears at once,
///     so only memory finds them again. Every
///     rightly judged turn earns points, shown at once; the whole memory is booked as one attempt
///     at the end (mastery, points, observation with every turn), with a bonus for few turns.
/// </summary>
public partial class WortMemoryView : ComponentBase, ITaskView
{
    private const string LogId = "wort-memory";
    private const int EndeDelayMs = 1200;

    private enum Phase
    {
        Spielen,
        Ende
    }

    [Parameter] public IChosenTask ChosenTask { get; set; } = null!;
    [Parameter] public EventCallback OnNext { get; set; }

    [Inject(Key = "AufgabenDB")] private IndexedDb AufgabenDb { get; set; } = null!;
    [Inject] private TaskSessionController Session { get; set; } = null!;

    private IChosenTask? _loadedForTask;
    private WortMemoryAufgabe _aufgabe = new(1, [], [], 0);
    private Phase _phase;
    private readonly List<int> _offen = [];

    // The words shown on top: the cards turned in this turn, kept after a found pair has left the board.
    private readonly List<string> _slots = [];
    private readonly HashSet<int> _weg = [];
    private readonly List<WortMemoryZug> _zuege = [];
    private bool _beantwortet;
    private DateTime _zweiteOffen;
    private string? _feedback;
    private bool _letzterRichtig;
    private int _punkte;
    private int _bonus;
    private int _bonusAnzeige;

    private bool KannAntworten => _phase == Phase.Spielen && _offen.Count == 2 && !_beantwortet;

    private int PunkteAnzeige => DifficultyInfo.Scale(_punkte, ChosenTask.Difficulty);

    /// <summary>Rows of 3 to 5 cards, as square as the card count allows.</summary>
    private int Spalten => _aufgabe.Karten.Count switch
    {
        6 => 3,
        10 or 14 or 15 => 5,
        _ => 4
    };

    private string SlotClass => !_beantwortet ? string.Empty
        : _letzterRichtig ? "memory-slot-richtig" : "memory-slot-falsch";

    protected override void OnParametersSet()
    {
        if (ReferenceEquals(ChosenTask, _loadedForTask))
            return;
        _loadedForTask = ChosenTask;

        _aufgabe = (WortMemoryAufgabe)ChosenTask.Payload;
        _phase = Phase.Spielen;
        _offen.Clear();
        _slots.Clear();
        _weg.Clear();
        _zuege.Clear();
        _beantwortet = false;
        _feedback = null;
        _punkte = 0;
        _bonus = 0;
        _bonusAnzeige = 0;
    }

    private void Aufdecken(int index)
    {
        if (_phase != Phase.Spielen || KannAntworten || _weg.Contains(index) || _offen.Contains(index))
            return;
        if (_beantwortet || _offen.Count == 0)
        {
            _offen.Clear();
            _slots.Clear();
            _beantwortet = false;
            _feedback = null;
        }

        _offen.Add(index);
        _slots.Add(_aufgabe.Karten[index]);
        if (_offen.Count == 2)
            _zweiteOffen = DateTime.Now;
    }

    private async Task Antwort(bool gleich)
    {
        if (!KannAntworten)
            return;
        var zug = new WortMemoryZug(_offen[0], _offen[1], _aufgabe.Karten[_offen[0]], _aufgabe.Karten[_offen[1]],
            gleich, (int)(DateTime.Now - _zweiteOffen).TotalMilliseconds);
        _zuege.Add(zug);
        _beantwortet = true;
        _letzterRichtig = zug.Richtig;
        if (zug.Richtig)
            _punkte += WortMemory.PunkteProZug;

        _feedback = (zug.Richtig, zug.Gleich) switch
        {
            (true, true) => "Richtig, ein Paar!",
            (true, false) => "Richtig, die sind verschieden.",
            (false, true) => "Falsch, die waren gleich!",
            (false, false) => "Falsch, die waren verschieden!"
        };

        // Anything but a found pair covers the cards and clears the words on top at once.
        if (!zug.Richtig || !zug.Gleich)
        {
            _offen.Clear();
            _slots.Clear();
            _beantwortet = false;
        }

        if (!zug.Richtig || !zug.Gleich)
            return;
        _weg.UnionWith(_offen);
        _offen.Clear();
        if (_weg.Count < _aufgabe.Karten.Count)
            return;

        var aufgabe = _aufgabe;
        await Task.Delay(EndeDelayMs);
        if (ReferenceEquals(aufgabe, _aufgabe))
            await Beenden();
    }

    private async Task Beenden()
    {
        if (_phase == Phase.Ende)
            return;
        _phase = Phase.Ende;

        var falsch = _zuege.Count(z => !z.Richtig);
        var geschafft = WortMemory.Geschafft(falsch, _zuege.Count);
        _bonus = geschafft ? WortMemory.Bonus(_aufgabe.Paare, _zuege.Count, _aufgabe.ZielZuege) : 0;
        _bonusAnzeige = DifficultyInfo.Scale(_bonus, ChosenTask.Difficulty);
        StateHasChanged();

        var db = AufgabenDb["LeseAufgaben"] ?? throw new InvalidOperationException("LeseAufgaben store missing");
        var id = SilbenLog.GenId(LogId, Skill.ReadWordMemory);
        var log = await db.GetItemAsync<SilbenLog>(id) ?? new SilbenLog { Id = id };
        log.Wort = LogId;
        log.Falsch = falsch;
        // Every turn as "first/second" with ✓ or ✗ for the verdict, = when "gleich" was said.
        var verlauf = string.Join(" ", _zuege.Select(z =>
            $"{z.WortA}/{z.WortB}{(z.AntwortGleich ? "=" : "≠")}{(z.Richtig ? "✓" : "✗")}"));
        var detail = $"Stufe {_aufgabe.Stufe}, {_aufgabe.Paare} Paare: {_zuege.Count} Züge (Ziel {_aufgabe.ZielZuege}), " +
                     $"{falsch} falsch | {verlauf}";
        var daten = WortMemory.Beobachtung(_aufgabe, _zuege, _bonus);

        if (geschafft)
        {
            log.Kompetenz.AddRichtig();
            await Session.RecordSuccess(ChosenTask, log.Kompetenz, _punkte, _bonus, detail, daten);
        }
        else
        {
            log.Kompetenz.AddFalsch();
            // RecordFailure books points unscaled; the points shown during the game were scaled.
            await Session.RecordFailure(ChosenTask, log.Kompetenz, PunkteAnzeige, 0, detail, daten);
        }

        if (!PlayMode.Koop)
            await db.StoreItemAsync(log);
    }

    private async Task Weiter()
    {
        await OnNext.InvokeAsync();
    }
}
