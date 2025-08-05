using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using System.Text.RegularExpressions;

namespace NoteDetectionApp.Views;

public sealed class FretboardView : ContentView
{
    // Visual config
    public int FretCount { get; set; } = 12;       // number of frets to display (0..FretCount)
    public int StringCount => _openMidi.Length;    // derived

    // Default: 4-string bass G D A E (top→bottom), MIDI: G2=43, D2=38, A1=33, E1=28
    private int[] _openMidi = new[] { 43, 38, 33, 28 };
    private string[] _stringNames = new[] { "G", "D", "A", "E" };

    private Grid _grid = new();
    private readonly Dictionary<(int stringIndex, int fret), Border> _cells = new();

    public FretboardView()
    {
        Content = _grid;
        BuildGrid();
    }

    public void ConfigureTuning(int[] openMidi, string[] stringNames)
    {
        if (openMidi.Length != stringNames.Length)
            throw new ArgumentException("openMidi and stringNames length mismatch");
        _openMidi = openMidi;
        _stringNames = stringNames;
        BuildGrid();
    }

    public void ClearHighlights()
    {
        foreach (var b in _cells.Values)
            b.BackgroundColor = Colors.Transparent;
    }

    public void HighlightNote(string noteName, bool exactOctave)
    {
        if (string.IsNullOrWhiteSpace(noteName)) { ClearHighlights(); return; }
        if (!TryParseNote(noteName, out int midi, out int pitchClass))
        {
            ClearHighlights();
            return;
        }

        ClearHighlights();

        for (int s = 0; s < _openMidi.Length; s++)
        {
            if (exactOctave)
            {
                int fret = midi - _openMidi[s];
                if (fret >= 0 && fret <= FretCount)
                    HighlightCell(s, fret);
            }
            else
            {
                // Light all fret positions within range that match the pitch class
                for (int f = 0; f <= FretCount; f++)
                {
                    int pc = (_openMidi[s] + f) % 12;
                    if (pc == pitchClass)
                        HighlightCell(s, f);
                }
            }
        }
    }

    private void HighlightCell(int stringIndex, int fret)
    {
        if (_cells.TryGetValue((stringIndex, fret), out var cell))
            cell.BackgroundColor = Colors.Orange; // minimalist accent
    }

    private void BuildGrid()
    {
        _grid.Children.Clear();
        _grid.RowDefinitions.Clear();
        _grid.ColumnDefinitions.Clear();
        _cells.Clear();

        // Rows: header (0) + strings
        _grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (int r = 0; r < _openMidi.Length; r++)
            _grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Star });

        // Cols: string label (0) + frets 0..FretCount
        _grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        for (int c = 0; c <= FretCount; c++)
            _grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });

        // Header row: fret numbers
        var empty = new Label { Text = "", Margin = new Thickness(4, 0) };
        _grid.Add(empty, 0, 0);
        for (int f = 0; f <= FretCount; f++)
        {
            var lbl = new Label
            {
                Text = f.ToString(),
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                FontSize = 12,
                Opacity = 0.6
            };
            _grid.Add(lbl, f + 1, 0);
        }

        // String rows
        for (int s = 0; s < _openMidi.Length; s++)
        {
            int row = s + 1; // account for header
            // String name in col 0
            var name = new Label
            {
                Text = _stringNames[s],
                VerticalTextAlignment = TextAlignment.Center,
                Margin = new Thickness(6, 0)
            };
            _grid.Add(name, 0, row);

            for (int f = 0; f <= FretCount; f++)
            {
                var cell = new Border
                {
                    Stroke = new SolidColorBrush(Colors.Gray),
                    StrokeThickness = 1,
                    BackgroundColor = Colors.Transparent,
                    Margin = new Thickness(f == 0 ? 2 : 0, 1, 0, 1), // slight nut margin
                    Padding = 0
                };
                _grid.Add(cell, f + 1, row);
                _cells[(s, f)] = cell;
            }
        }
    }

    private static readonly string[] NoteNames = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };
    private static bool TryParseNote(string note, out int midi, out int pitchClass)
    {
        midi = -1; pitchClass = -1;
        // Accept forms like C#3, F2, A#1
        var m = Regex.Match(note.Trim(), "^([A-Ga-g])(#?)(-?\\d+)$");
        if (!m.Success) return false;
        string letter = m.Groups[1].Value.ToUpperInvariant();
        bool sharp = m.Groups[2].Value == "#";
        if (!int.TryParse(m.Groups[3].Value, out int octave)) return false;

        int idx = Array.IndexOf(NoteNames, sharp ? letter + "#" : letter);
        if (idx < 0) // handle natural names when sharp array lookup fails
        {
            idx = Array.IndexOf(NoteNames, letter);
            if (idx < 0) return false;
        }

        midi = (octave + 1) * 12 + idx;   // MIDI: C4=60 ⇒ (4+1)*12 + 0
        pitchClass = ((midi % 12) + 12) % 12;
        return true;
    }
}