namespace SpQuest.App.Engine;

/// <summary>1 行の文字を入れてもらう小さな窓 (日本語入力ができるよう、普通の TextBox を使う)。</summary>
public sealed class InputDialog : Form
{
    private readonly TextBox _box = new() { Dock = DockStyle.Top };

    private InputDialog(string question, string initial)
    {
        Text = "管理者クエスト SharePoint 編";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = MaximizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(640, 110);
        Font = new Font("Yu Gothic UI", 10f);
        var label = new Label { Text = question, Dock = DockStyle.Top, Height = 44, Padding = new Padding(6) };
        _box.Text = initial;
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Width = 90, Height = 30, Anchor = AnchorStyles.Right | AnchorStyles.Bottom };
        var cancel = new Button { Text = "キャンセル", DialogResult = DialogResult.Cancel, Width = 90, Height = 30, Anchor = AnchorStyles.Right | AnchorStyles.Bottom };
        ok.Location = new Point(ClientSize.Width - 196, ClientSize.Height - 36);
        cancel.Location = new Point(ClientSize.Width - 100, ClientSize.Height - 36);
        Controls.Add(ok);
        Controls.Add(cancel);
        Controls.Add(_box);
        Controls.Add(label);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public static string? Ask(IWin32Window? owner, string question, string initial)
    {
        using var d = new InputDialog(question, initial);
        return d.ShowDialog(owner) == DialogResult.OK ? d._box.Text : null;
    }
}
