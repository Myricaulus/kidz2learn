using Kidz2Learn.Entities;
using Kidz2Learn.Model;
using Kidz2Learn.Model.Lesen;
using Kidz2Learn.Model.Tasks;
using Kidz2Learn.Model.Tasks.TaskDefs;
using Kidz2Learn.Pages.SilbenChallenge;
using Kidz2Learn.Services;
using Microsoft.AspNetCore.Components;
using Tavenem.Blazor.IndexedDB;

namespace Kidz2Learn.Components.TaskViews;

/// <summary>
///     "artikel-turbo" view: one word at a time for <see cref="EventLaunchOptions.TargetDuration" />
///     after a "Los!" (<see cref="ArtikelTurbo" />). A noun is checked once both article columns have
///     a choice, "kein Nomen" right away. A wrong answer only shakes the word and clears the choice;
///     the next word comes when this one is right or skipped. The whole round is scored as one
///     attempt at the end.
/// </summary>
public partial class ArtikelTurboView : ComponentBase, ITaskView, IDisposable
{
    private const string LogId = "artikel-turbo";
    private const int TickMs = 200;

    private enum Phase
    {
        Start,
        Laeuft,
        Ende
    }

    [Parameter] public IChosenTask ChosenTask { get; set; } = null!;
    [Parameter] public EventCallback OnNext { get; set; }

    [Inject(Key = "AufgabenDB")] private IndexedDb AufgabenDb { get; set; } = null!;
    [Inject] private TaskSessionController Session { get; set; } = null!;

    private readonly Random _rng = new();
    private readonly HashSet<string> _gezeigt = [];
    private readonly List<BeobachtungsItem> _items = [];
    private CancellationTokenSource? _uhr;
    private IChosenTask? _loadedForTask;

    private Phase _phase;
    private int _sekunden;
    private DateTime _start;
    private DateTime _ende;
    private ArtikelWort _wort = new(string.Empty, Wortart.Nomen, null);
    private DateTime _wortStart;
    private string? _einzahl;
    private string? _mehrzahl;
    private int _fehlversuche;
    private int _geschafft;
    private int _ersterVersuch;
    private int _uebersprungen;
    private int _wortartenGetroffen;
    private int _basisPunkte;
    private int _bonusPunkte;

    // Bumped on every new word and wrong answer; keys the word so its animation restarts.
    private int _anzeigeCount;
    private string _blitz = string.Empty;

    private double RestProzent =>
        Math.Clamp((_ende - DateTime.Now).TotalMilliseconds / (_ende - _start).TotalMilliseconds * 100, 0, 100);

    protected override void OnParametersSet()
    {
        if (ReferenceEquals(ChosenTask, _loadedForTask))
            return;
        _loadedForTask = ChosenTask;

        var launch = (EventLaunchOptions)ChosenTask.Payload;
        _sekunden = (int)(launch.TargetDuration ?? ArtikelTurbo.Dauer).TotalSeconds;
        _phase = Phase.Start;
        _geschafft = 0;
        _ersterVersuch = 0;
        _uebersprungen = 0;
        _wortartenGetroffen = 0;
        _basisPunkte = 0;
        _bonusPunkte = 0;
        _gezeigt.Clear();
        _items.Clear();
    }

    private void Start()
    {
        Session.BeginTask();
        _start = DateTime.Now;
        _ende = _start.AddSeconds(_sekunden);
        _phase = Phase.Laeuft;
        NaechstesWort(string.Empty);

        _uhr = new CancellationTokenSource();
        _ = Uhr(_uhr.Token);
    }

    private async Task Uhr(CancellationToken token)
    {
        try
        {
            while (DateTime.Now < _ende)
            {
                await Task.Delay(TickMs, token);
                await InvokeAsync(StateHasChanged);
            }

            await InvokeAsync(Beenden);
        }
        catch (TaskCanceledException)
        {
        }
    }

    private void NaechstesWort(string blitz)
    {
        _wort = ArtikelTurbo.Naechstes(_rng, _gezeigt);
        _wortStart = DateTime.Now;
        _fehlversuche = 0;
        AuswahlLoeschen();
        _blitz = blitz;
        _anzeigeCount++;
    }

    private void AuswahlLoeschen()
    {
        _einzahl = null;
        _mehrzahl = null;
    }

    private void WaehleEinzahl(string artikel)
    {
        _einzahl = artikel;
        PruefeArtikel();
    }

    private void WaehleMehrzahl(string artikel)
    {
        _mehrzahl = artikel;
        PruefeArtikel();
    }

    private void PruefeArtikel()
    {
        if (_einzahl is not null && _mehrzahl is not null)
            Werten(new ArtikelAntwort(_einzahl, _mehrzahl));
    }

    private void KeinNomen(Wortart? wortart)
    {
        Werten(new ArtikelAntwort(KeinNomen: true, Wortart: wortart));
    }

    private int MsSeitWort => (int)(DateTime.Now - _wortStart).TotalMilliseconds;

    private void Werten(ArtikelAntwort antwort)
    {
        if (_phase != Phase.Laeuft)
            return;
        _items.Add(ArtikelTurbo.Item(_wort, antwort, MsSeitWort));

        if (!ArtikelTurbo.Richtig(_wort, antwort))
        {
            _fehlversuche++;
            AuswahlLoeschen();
            _blitz = "artikel-falsch";
            _anzeigeCount++;
            return;
        }

        var (basis, bonus) = ArtikelTurbo.Punkte(_wort, antwort, _fehlversuche);
        _basisPunkte += basis;
        _bonusPunkte += bonus;
        _geschafft++;
        if (_fehlversuche == 0)
            _ersterVersuch++;
        if (bonus > 0)
            _wortartenGetroffen++;
        NaechstesWort("artikel-richtig");
    }

    private void Ueberspringen()
    {
        if (_phase != Phase.Laeuft)
            return;
        _items.Add(ArtikelTurbo.Item(_wort, null, MsSeitWort));
        _uebersprungen++;
        NaechstesWort(string.Empty);
    }

    private async Task Beenden()
    {
        if (_phase != Phase.Laeuft)
            return;
        _phase = Phase.Ende;
        StateHasChanged();

        var db = AufgabenDb["LeseAufgaben"] ?? throw new InvalidOperationException("LeseAufgaben store missing");
        var id = SilbenLog.GenId(LogId, Skill.ReadArticle);
        var log = await db.GetItemAsync<SilbenLog>(id) ?? new SilbenLog { Id = id };
        var falsch = _items.Count(i => i.Ergebnis == "falsch");
        log.Wort = LogId;
        log.Falsch = falsch;
        var verlauf = string.Join(" ", _items.Select(i =>
            $"{i.Text}:{i.Antwort ?? "-"}{(i.Ergebnis == "richtig" ? "✓" : "✗")}{i.Ms / 1000.0:0.0}"));
        var detail = $"{_sekunden} s: {_geschafft} geschafft, {falsch} Fehlversuche, " +
                     $"{_uebersprungen} übersprungen | {verlauf}";
        var daten = new BeobachtungsDaten(Items: [.. _items]);

        if (ArtikelTurbo.Geschafft(_ersterVersuch, _geschafft, _uebersprungen))
        {
            log.Kompetenz.AddRichtig();
            await Session.RecordSuccess(ChosenTask, log.Kompetenz, _basisPunkte, _bonusPunkte, detail, daten);
        }
        else
        {
            log.Kompetenz.AddFalsch();
            await Session.RecordFailure(ChosenTask, log.Kompetenz, _basisPunkte / 2, _bonusPunkte / 2, detail,
                daten);
        }

        if (!PlayMode.Koop)
            await db.StoreItemAsync(log);
    }

    private async Task Weiter()
    {
        await OnNext.InvokeAsync();
    }

    public void Dispose()
    {
        _uhr?.Cancel();
        _uhr?.Dispose();
    }
}
