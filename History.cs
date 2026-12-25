using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

sealed class RecentCopies
{
    public sealed class Entry
    {
        public string Kind, Value;
        public DateTime Time;
        public string Preview
        {
            get {
                return Value.Substring(0, Math.Min(Value.Length, 160))
                    .Replace('\r', ' ')
                    .Replace('\n', ' ')
                    .Replace('\t', ' ')
                    .Trim();
            }
        }
    }
    readonly List<Entry> items = new List<Entry>();
    public int Count
    {
        get {
            return items.Count;
        }
    }
    public Entry this[int index]
    {
        get
        {
            return items[index];
        }
    }
    public void Add(string kind, string value)
    {
        if (String.IsNullOrEmpty(value))
            return;
        items.RemoveAll(entry => entry.Value == value);
        items.Insert(0, new Entry { Kind = kind, Value = value, Time = DateTime.Now });
        if (items.Count > 10)
            items.RemoveAt(10);
    }
    public void Remove(int index)
    {
        items.RemoveAt(index);
    }
    public void Clear()
    {
        items.Clear();
    }
}

partial class PanelForm
{
    internal Action<string> copyHistory = Reader.Copy;
    readonly RecentCopies recent = new RecentCopies();
    readonly List<Tile> historyButtons = new List<Tile>();
    Control[] home;
    Tile recentButton, previous, next, clear;
    readonly Tile[] entries = new Tile[4], deletes = new Tile[4];
    bool historyOpen, confirmClear;
    int page;
    string feedback;
    public void Remember(string kind, string value)
    {
        recent.Add(kind, value);
        recentButton.Invalidate();
    }
    Tile HistoryButton(string name, int x, int y, int w, int h, Action action, Action<Graphics, bool> draw)
    {
        var tile = new Tile(name, x, y, w, h, action, draw) { Visible = false };
        Controls.Add(tile);
        historyButtons.Add(tile);
        return tile;
    }
    void InitHistory()
    {
        recentButton =
            new Tile("Son kopyalananlar", 20, 261, 322, 46, delegate { ShowHistory(true); },
                     delegate(Graphics g, bool hot) {
                         Ink.Box(g, hot ? Ink.Line : Ink.Card, 0, 0, 321, 45, 12);
                         using (var pen = new Pen(Ink.Muted, 1.6f))
                         {
                             g.DrawEllipse(pen, 17, 14, 18, 18);
                             g.DrawLines(pen, new[] { new Point(26, 17), new Point(26, 23), new Point(30, 25) });
                             g.DrawLines(pen, new[] { new Point(298, 18), new Point(303, 23), new Point(298, 28) });
                         }
                         Ink.Label(g, "Son kopyalananlar", 46, 0, 194, 45, 14, Ink.Text, true);
                         Ink.Label(g, recent.Count.ToString(), 244, 0, 42, 45, 14, Ink.Mint, true, true);
                     });
        Controls.Add(recentButton);
        recentButton.TabIndex = 3;
        home = new Control[Controls.Count];
        Controls.CopyTo(home, 0);
        HistoryButton("Geri",16,13,36,36,delegate{
            ShowHistory(false);},delegate(Graphics g,bool hot){
            using(var pen=new Pen(hot?Ink.Mint:Ink.Text,2)){
                g.DrawLines(pen,new[]{new Point(21,10),new Point(13,18),new Point(21,26)});
    }
});
clear = HistoryButton("Tümünü temizle", 245, 13, 100, 36,
                      delegate {
                          if (confirmClear)
                          {
                              recent.Clear();
                              page = 0;
                              RefreshHistory("Geçmiş temizlendi");
                          }
                          else
                          {
                              confirmClear = true;
                              feedback = "Tüm kayıtlar silinsin mi?";
                              Invalidate(true);
                          }
                      },
                      delegate(Graphics g, bool hot) {
                          Ink.Label(g, confirmClear ? "Evet, sil" : "Temizle", 0, 0, 100, 36, 13,
                                    hot || confirmClear ? Color.Salmon : Ink.Muted, true, true);
                      });
for (int i = 0; i < 4; i++)
{
    int row = i;
    entries[i] = HistoryButton("Kopyala", 20, 83 + i * 56, 278, 52,
                               delegate {
                                   int index = page * 4 + row;
                                   if (index >= recent.Count)
                                       return;
                                   var entry = recent[index];
                                   try
                                   {
                                       copyHistory(entry.Value);
                                   }
                                   catch (Exception)
                                   {
                                       RefreshHistory("Panoya kopyalanamadı");
                                       return;
                                   }
                                   Remember(entry.Kind, entry.Value);
                                   page = 0;
                                   RefreshHistory("Kopyalandı   ·   Ctrl + V ile yapıştır");
                               },
                               delegate(Graphics g, bool hot) {
                                   int index = page * 4 + row;
                                   if (index >= recent.Count)
                                       return;
                                   var item = recent[index];
                                   Ink.Box(g, hot ? Ink.Line : Ink.Card, 0, 0, 300, 51, 10);
                                   Ink.Label(g, item.Kind + "   ·   " + item.Time.ToString("HH:mm"), 12, 3, 258, 19, 12,
                                             Ink.Mint, true);
                                   Ink.Label(g, item.Preview, 12, 21, 258, 26, 14, Ink.Text);
                               });
    deletes[i] = HistoryButton("Kaydı sil", 298, 83 + i * 56, 44, 52,
                               delegate {
                                   int index = page * 4 + row;
                                   if (index < recent.Count)
                                       recent.Remove(index);
                                   RefreshHistory("Kayıt silindi");
                               },
                               delegate(Graphics g, bool hot) {
                                   Ink.Box(g, Ink.Card, -12, 0, 55, 51, 10);
                                   using (var p = new Pen(hot ? Color.Salmon : Ink.Muted, 1.6f))
                                   {
                                       g.DrawLine(p, 16, 21, 26, 31);
                                       g.DrawLine(p, 26, 21, 16, 31);
                                   }
                               });
}
previous = HistoryButton("Önceki", 20, 312, 84, 38,
                         delegate {
                             page--;
                             RefreshHistory(null);
                         },
                         delegate(Graphics g, bool hot) {
                             Ink.Label(g, "‹  Önceki", 0, 0, 84, 38, 14, hot ? Ink.Mint : Ink.Text, true, true);
                         });
next = HistoryButton("Sonraki", 258, 312, 84, 38,
                     delegate {
                         page++;
                         RefreshHistory(null);
                     },
                     delegate(Graphics g, bool hot) {
                         Ink.Label(g, "Sonraki  ›", 0, 0, 84, 38, 14, hot ? Ink.Mint : Ink.Text, true, true);
                     });
}
void ShowHistory(bool show)
{
    historyOpen = show;
    SuspendLayout();
    foreach (var c in home)
        c.Visible = !show;
    foreach (var c in historyButtons)
        c.Visible = show;
    page = 0;
    if (show)
        RefreshHistory(null);
    ResumeLayout();
    Invalidate(true);
}
void RefreshHistory(string text)
{
    confirmClear = false;
    feedback = text;
    page = Math.Max(0, Math.Min(page, (recent.Count - 1) / 4));
    for (int i = 0; i < 4; i++)
    {
        entries[i].Visible = deletes[i].Visible = page * 4 + i < recent.Count;
    }
    previous.Visible = page > 0;
    next.Visible = (page + 1) * 4 < recent.Count;
    clear.Visible = recent.Count > 0;
    Invalidate(true);
}
void DrawHistory(Graphics g)
{
    Ink.Label(g, "Son kopyalananlar", 53, 10, 194, 42, 18, Ink.Text, true);
    Ink.Label(g, feedback ?? "Tekrar kopyalamak için bir kayda tıkla.", 20, 46, 325, 26, 13,
              confirmClear       ? Color.Salmon
              : feedback == null ? Ink.Muted
                                 : Ink.Mint);
    if (recent.Count == 0)
    {
        Ink.Scan(g, 181, 143, Ink.Mint);
        Ink.Label(g, "Henüz kayıt yok", 16, 164, 330, 30, 17, Ink.Text, true, true);
        Ink.Label(g, "İlk taraman burada görünecek.", 10, 195, 342, 28, 14, Ink.Muted, false, true);
    }
    Ink.Label(g, recent.Count > 4 ? (page + 1) + " / " + ((recent.Count + 3) / 4) : "Çıkışta geçmiş silinir", 70, 312,
              222, 38, 13, Ink.Muted, false, true);
}
protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
{
    if (historyOpen && keyData == Keys.Escape)
    {
        ShowHistory(false);
        return true;
    }
    return base.ProcessCmdKey(ref msg, keyData);
}
}
