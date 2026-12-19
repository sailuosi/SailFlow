using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace sailflow.scenario.wpf;

/// <summary>
/// WPF TextBlock 默认不可划选。为窗口提供：悬停 Ctrl+C 复制、右键复制当前文本。
/// </summary>
static class TextCopyAssist
{
    static readonly DependencyProperty AttachedProperty =
        DependencyProperty.RegisterAttached(
            "Attached",
            typeof(bool),
            typeof(TextCopyAssist),
            new PropertyMetadata(false));

    public static void Attach(Window window)
    {
        if (window.GetValue(AttachedProperty) is true)
            return;
        window.SetValue(AttachedProperty, true);

        window.PreviewKeyDown += OnPreviewKeyDown;
        window.PreviewMouseRightButtonUp += OnPreviewMouseRightButtonUp;
    }

    static void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.C || (Keyboard.Modifiers & ModifierKeys.Control) != ModifierKeys.Control)
            return;
        if (Keyboard.FocusedElement is TextBox or PasswordBox or RichTextBox)
            return;

        var text = ResolveText(Mouse.DirectlyOver as DependencyObject)
                   ?? ResolveText(Keyboard.FocusedElement as DependencyObject);
        if (string.IsNullOrEmpty(text))
            return;

        try
        {
            Clipboard.SetText(text);
            e.Handled = true;
        }
        catch
        {
            // clipboard may be locked by another process
        }
    }

    static void OnPreviewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Window window)
            return;
        if (e.OriginalSource is TextBox or PasswordBox)
            return;

        var text = ResolveText(e.OriginalSource as DependencyObject);
        if (string.IsNullOrWhiteSpace(text))
            return;

        var menu = new ContextMenu
        {
            Placement = PlacementMode.MousePoint,
            PlacementTarget = window
        };
        var item = new MenuItem { Header = "复制" };
        item.Click += (_, _) =>
        {
            try { Clipboard.SetText(text); }
            catch { /* ignore */ }
        };
        menu.Items.Add(item);
        menu.IsOpen = true;
        e.Handled = true;
    }

    static string? ResolveText(DependencyObject? start)
    {
        for (var d = start; d != null; d = VisualTreeHelper.GetParent(d) ?? LogicalTreeHelper.GetParent(d))
        {
            switch (d)
            {
                case TextBox box when !string.IsNullOrEmpty(box.SelectedText):
                    return box.SelectedText;
                case TextBox box:
                    return box.Text;
                case TextBlock block:
                    return Flatten(block);
                case DataGridCell cell:
                    return CellText(cell);
            }
        }

        return null;
    }

    static string? CellText(DataGridCell cell)
    {
        if (cell.Content is TextBlock tb)
            return Flatten(tb);
        if (cell.Content is TextBox box)
            return box.Text;
        return cell.Content?.ToString();
    }

    static string Flatten(TextBlock block)
    {
        if (block.Inlines.Count == 0)
            return block.Text ?? "";

        var sb = new StringBuilder();
        foreach (var inline in block.Inlines)
        {
            if (inline is Run run)
                sb.Append(run.Text);
            else if (inline is LineBreak)
                sb.AppendLine();
            else
                sb.Append(new TextRange(inline.ContentStart, inline.ContentEnd).Text);
        }

        return sb.ToString();
    }
}
