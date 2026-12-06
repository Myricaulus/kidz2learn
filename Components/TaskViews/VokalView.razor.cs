using Kidz2Learn.Model;
using Kidz2Learn.Model.Lesen;
using Kidz2Learn.Model.Tasks;
using Kidz2Learn.Pages.SilbenChallenge;
using Kidz2Learn.Services;
using Microsoft.AspNetCore.Components;
using Tavenem.Blazor.IndexedDB;

namespace Kidz2Learn.Components.TaskViews;

/// <summary>
///     "vokal" view ("Wie schreibt man mich?"): spellings of one word to pick the right one from,
///     either below three riddle clues or alone - then the word is played once when it has a
///     recording, and again on "Anhören". A wrong pick greys that option out and the child picks
///     again. The solved word is played when it has a recording.
/// </summary>
public partial class VokalView : ComponentBase, ITaskView
{
    private const int CorrectDelayMs = 1400;

    [Parameter] public IChosenTask ChosenTask { get; set; } = null!;
    [Parameter] public EventCallback OnNext { get; set; }

    [Inject(Key = "AufgabenDB")] private IndexedDb AufgabenDb { get; set; } = null!;
    [Inject] private AudioStatusService Audio { get; set; } = null!;
    [Inject] private LoggerService Logger { get; set; } = null!;
    [Inject] private TaskSessionController Session { get; set; } = null!;

    private IChosenTask? _loadedForTask;
    private VokalAufgabe _aufgabe = new(string.Empty, VokalArt.Ohne, [], [], new Dictionary<string, string>());
    private string? _audio;
    private bool _audioPending;
    private readonly HashSet<string> _wrongPicks = [];
    private bool _isProcessing;
    private bool _solved;
    private string? _feedbackText;
    private int _correctCount;
    private int _wrongCount;

    // This word's history as it stood when the child first picked, so wrong picks in this very
    // round don't count toward it.
    private double? _anteilRichtig;

    protected override void OnParametersSet()
    {
        if (ReferenceEquals(ChosenTask, _loadedForTask))
            return;
        _loadedForTask = ChosenTask;

        _aufgabe = (VokalAufgabe)ChosenTask.Payload;
        _audio = WordAudio.PathFor(_aufgabe.Richtig);
        _audioPending = !_aufgabe.MitRaetsel && _audio is not null;
        _wrongPicks.Clear();
        _solved = false;
        _feedbackText = null;
        _isProcessing = false;
        _anteilRichtig = null;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_audioPending || _audio is null)
            return;
        _audioPending = false;
        await Audio.PlayWordAsync(_audio);
    }

    private async Task Anhoeren()
    {
        if (_audio is null)
            return;
        Session.NoteVorgespielt();
        await Audio.PlayWordAsync(_audio);
    }

    private string OptionClass(string option)
    {
        if (_wrongPicks.Contains(option))
            return "lese-option-falsch";
        return _solved && option == _aufgabe.Richtig ? "lese-option-richtig" : string.Empty;
    }

    private async Task Pick(string option)
    {
        if (_isProcessing)
            return;
        _isProcessing = true;

        var db = AufgabenDb["LeseAufgaben"] ?? throw new InvalidOperationException("LeseAufgaben store missing");
        var id = SilbenLog.GenId(_aufgabe.Richtig, Skill.ReadVowelLength);
        var log = await db.GetItemAsync<SilbenLog>(id) ?? new SilbenLog { Id = id };
        _anteilRichtig ??= RaetselPunkte.AnteilRichtig(log.Kompetenz);
        log.Wort = $"Schreibweise: {_aufgabe.Richtig}";
        var hinweise = _aufgabe.MitRaetsel ? $"{string.Join(" ", _aufgabe.Hinweise)} | " : string.Empty;
        var detail = $"{hinweise}[{string.Join(", ", _aufgabe.Optionen)}] → {option} ({_aufgabe.Fehlerarten[option]})";
        var daten = VokalBeobachtung.Fuer(_aufgabe, option, _audio is not null);

        if (option == _aufgabe.Richtig)
        {
            _solved = true;
            _correctCount++;
            _feedbackText = "Richtig!";
            if (_audio is not null)
                _ = Audio.PlayWordAsync(_audio);
            log.Falsch = _wrongPicks.Count;
            log.Kompetenz.AddRichtig();
            var points = VokalPunkte.Berechne(_aufgabe, _anteilRichtig.Value, _wrongPicks.Count > 0);
            await Session.RecordSuccess(ChosenTask, log.Kompetenz, points, points, detail, daten);
            StateHasChanged();

            _ = Task.Delay(CorrectDelayMs)
                .ContinueWith(async _ => await InvokeAsync(() => OnNext.InvokeAsync()));
        }
        else
        {
            _wrongPicks.Add(option);
            _wrongCount++;
            _feedbackText = _aufgabe.MitRaetsel ? "Nochmal! Schau dir die Wörter genau an." : "Nochmal! Schau genau hin.";
            log.Falsch = _wrongPicks.Count;
            log.Kompetenz.AddFalsch();
            await Session.RecordFailure(ChosenTask, log.Kompetenz, 0, 0, detail, daten);
            _isProcessing = false;
        }

        if (!PlayMode.Koop)
            await db.StoreItemAsync(log);
        Logger.Log(log.ToRenderFragment());
    }
}
