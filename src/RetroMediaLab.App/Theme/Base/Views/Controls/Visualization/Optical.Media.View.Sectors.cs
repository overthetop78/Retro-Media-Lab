using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Input;

namespace RetroMediaLab.App.Views.Controls.Visualization;

public partial class OpticalMediaView
{
    public event Action<int, long>? SectorRequested;

    private void UpdateSectorSelection()
    {
        SectorAddress.IsEnabled = _selectedTrack is not null;
        SectorAddress.Text = _selectedTrack?.FirstSector.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        SetSectorContents([], string.Empty);
    }

    public void SetSectorContents(ReadOnlySpan<byte> bytes, string status, ReadOnlySpan<byte> subchannels = default)
    {
        var text = new StringBuilder();
        AppendHex(text, bytes);
        if (!subchannels.IsEmpty)
        {
            text.AppendLine().AppendLine(subchannels.Length == 16 ? "Q" : "P–W");
            AppendHex(text, subchannels);
        }
        SectorContents.Text = text.ToString();
        SectorStatus.Text = status;
    }

    private static void AppendHex(StringBuilder text, ReadOnlySpan<byte> bytes)
    {
        for (int offset = 0; offset < bytes.Length; offset += 16)
        {
            text.Append(offset.ToString("X4", CultureInfo.InvariantCulture)).Append("  ");
            int count = Math.Min(16, bytes.Length - offset);
            for (int i = 0; i < 16; i++)
                text.Append(i < count ? bytes[offset + i].ToString("X2", CultureInfo.InvariantCulture) : "  ").Append(' ');
            text.Append(" ");
            for (int i = 0; i < count; i++)
                text.Append(bytes[offset + i] is >= 32 and <= 126 ? (char)bytes[offset + i] : '.');
            text.AppendLine();
        }
    }

    private void ReadSector_Click(object sender, RoutedEventArgs e) => RequestSector(0);
    private void PreviousSector_Click(object sender, RoutedEventArgs e) => RequestSector(-1);
    private void NextSector_Click(object sender, RoutedEventArgs e) => RequestSector(1);
    private void SectorAddress_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        RequestSector(0);
        e.Handled = true;
    }

    private void RequestSector(int delta)
    {
        if (_selectedTrack is not { } track || !long.TryParse(SectorAddress.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long lba))
            return;
        if (delta != 0)
            lba = Math.Clamp(lba + delta, track.FirstSector, checked(track.FirstSector + track.SectorCount - 1));
        SectorAddress.Text = lba.ToString(CultureInfo.InvariantCulture);
        SectorRequested?.Invoke(track.TrackNumber, lba);
    }
}
