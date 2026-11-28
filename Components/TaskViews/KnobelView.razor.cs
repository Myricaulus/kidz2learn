using Kidz2Learn.Entities;
using Kidz2Learn.Model;
using Kidz2Learn.Model.Lesen;
using Kidz2Learn.Model.Tasks;
using Kidz2Learn.Pages.SilbenChallenge;
using Kidz2Learn.Services;
using Microsoft.AspNetCore.Components;
using Tavenem.Blazor.IndexedDB;

namespace Kidz2Learn.Components.TaskViews;

/// <summary>
///     "knobelei" view (<see cref="Knobelgeschichten" />): the story one sentence per line, the
///     question framed below it, and the options. Two tries: after a wrong pick the option is greyed
///     out and all are locked for a moment to read again; a second wrong pick shows the solution and
///     moves on to a new story. Half points on the second try, wrong picks cost nothing.
/// </summary>
public partial class KnobelView : ComponentBase, ITaskView
{
    private const int CorrectDelayMs = 1400;
    private const int NochmalLesenMs = 4000;
    private const int LoesungMs = 4000;
    private const int Versuche = 2;

    [Parameter] public IChosenTask ChosenTask { get; set; } = null!;
    [Parameter] public EventCallback OnNext { get; set; }

    [Inject(Key = "AufgabenDB")] private IndexedDb AufgabenDb { get; set; } = null!;
    [Inject] private AudioStatusService Audio { get; set; } = null!;
    [Inject] private LoggerService Logger { get; set; } = null!;
    [Inject] private TaskSessionController Session { get; set; } = null!;

    private IChosenTask? _loadedForTask;
    private Knobelei _aufgabe = new(KnobelArt.Wanderung, 1, [], string.Empty, string.Empty, [], string.Empty);
    private readonly HashSet<string> _wrongPicks = [];
    private bool _isProcessing;
    private bool _solved;
    private bool _aufgeloest;
    private string? _feedbackText;
    private int _correctCount;
    private int _wrongCount;

    protected override void OnParametersSet()
    {
        if (ReferenceEquals(ChosenTask, _loadedForTask))
            return;
        _loadedForTask = ChosenTask;

        _aufgabe = (Knobelei)ChosenTask.Payload;
        _wrongPicks.Clear();
        _solved = false;
        _aufgeloest = false;
        _feedbackText = null;
        _isProcessing = false;
    }

    private string OptionClass(string option)
    {
        if (_wrongPicks.Contains(option))
            return "lese-option-falsch";
        return (_solved || _aufgeloest) && option == _aufgabe.Richtig ? "lese-option-richtig" : string.Empty;
    }

    private async Task Pick(string option)
    {
        if (_isProcessing)
            return;
        _isProcessing = true;

        if (WordAudio.PathFor(option) is { } audio)
            _ = Audio.PlayWordAsync(audio);

        var db = AufgabenDb["LeseAufgaben"] ?? throw new InvalidOperationException("LeseAufgaben store missing");
        // Stories are generated, so the history is kept per kind and level.
        var id = SilbenLog.GenId($"{_aufgabe.Art}|{_aufgabe.Stufe}", Skill.ReadLogicStory);
        var log = await db.GetItemAsync<SilbenLog>(id) ?? new SilbenLog { Id = id };
        log.Wort = $"Knobelei: {_aufgabe.Art} {_aufgabe.Stufe}";
        var detail = $"{string.Join(" ", _aufgabe.Saetze)} | {_aufgabe.Frage} → {option}";
        var daten = Knobelbeobachtung.Fuer(_aufgabe, option);

        if (option == _aufgabe.Richtig)
        {
            _solved = true;
            _correctCount++;
            _feedbackText = "Richtig!";
            log.Falsch = _wrongPicks.Count;
            log.Kompetenz.AddRichtig();
            var points = LesePunkte.ForText([.. _aufgabe.Saetze, _aufgabe.Frage]) / (_wrongPicks.Count > 0 ? 2 : 1);
            await Session.RecordSuccess(ChosenTask, log.Kompetenz, points, points, detail, daten);
            StateHasChanged();
            Weiter(CorrectDelayMs);
        }
        else
        {
            _wrongPicks.Add(option);
            _wrongCount++;
            _aufgeloest = _wrongPicks.Count >= Versuche;
            _feedbackText = _aufgeloest
                ? $"Richtig war: {_aufgabe.Richtig}"
                : "Lies alles noch einmal. Ein Versuch bleibt.";
            log.Falsch = _wrongPicks.Count;
            log.Kompetenz.AddFalsch();
            await Session.RecordFailure(ChosenTask, log.Kompetenz, 0, 0, detail, daten);
            StateHasChanged();
            if (_aufgeloest)
                Weiter(LoesungMs);
            else
                Entsperren();
        }

        if (!PlayMode.Koop)
            await db.StoreItemAsync(log);
        Logger.Log(log.ToRenderFragment());
    }

    private void Weiter(int nachMs)
    {
        _ = Task.Delay(nachMs).ContinueWith(async _ => await InvokeAsync(() => OnNext.InvokeAsync()));
    }

    private void Entsperren()
    {
        var aufgabe = _aufgabe;
        _ = Task.Delay(NochmalLesenMs).ContinueWith(async _ => await InvokeAsync(() =>
        {
            if (!ReferenceEquals(aufgabe, _aufgabe))
                return;
            _isProcessing = false;
            StateHasChanged();
        }));
    }
}
