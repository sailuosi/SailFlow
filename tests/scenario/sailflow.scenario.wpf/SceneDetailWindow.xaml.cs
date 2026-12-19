using System.Text;
using System.Windows;
using sailflow.scenario.wpf.Models;

namespace sailflow.scenario.wpf;

public partial class SceneDetailWindow : Window
{
    readonly SceneCardVm _card;

    public SceneDetailWindow(SceneCardVm card)
    {
        InitializeComponent();
        _card = card;
        Title = $"现场详情 · {card.Title}";
        HeadTitle.Text = card.Title;
        HeadBadge.Text = string.IsNullOrWhiteSpace(card.Badge) ? "—" : card.Badge;
        HeadSubtitle.Text = card.Subtitle;
        HeadMeta.Text = string.Join("  ·  ",
            new[] { card.Meta, card.Detail }.Where(s => !string.IsNullOrWhiteSpace(s)));
        FieldList.ItemsSource = card.Fields;
        CopyBtn.IsEnabled = card.Fields.Count > 0;
    }

    void Copy_Click(object sender, RoutedEventArgs e)
    {
        var sb = new StringBuilder();
        sb.AppendLine(_card.Title);
        if (!string.IsNullOrWhiteSpace(_card.Badge)) sb.AppendLine($"状态: {_card.Badge}");
        if (!string.IsNullOrWhiteSpace(_card.Subtitle)) sb.AppendLine(_card.Subtitle);
        if (!string.IsNullOrWhiteSpace(_card.Meta)) sb.AppendLine(_card.Meta);
        if (!string.IsNullOrWhiteSpace(_card.Detail)) sb.AppendLine(_card.Detail);
        sb.AppendLine("---");
        foreach (var f in _card.Fields)
            sb.AppendLine($"{f.Key}\t{f.Value}");
        try
        {
            Clipboard.SetText(sb.ToString());
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "复制失败: " + ex.Message, "现场详情", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    void Close_Click(object sender, RoutedEventArgs e) => Close();
}
