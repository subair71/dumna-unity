using UnityEngine;
namespace Dumna
{
public sealed partial class DumnaGame
{
    // One screen of the game. The active one is picked by DumnaGame.mode; screens are nested so
    // they can call the game's transitions directly while the drawing code stays out of the run loop.
    abstract class View
    {
        protected readonly DumnaGame game;
        protected static readonly Color dark = Ui.Dark, mint = Ui.Mint, honey = Ui.Honey, night = Ui.Night;
        protected View(DumnaGame owner) { game = owner; }
        protected Ui ui => game.ui;
        protected Journal book => game.book;
        protected Trail trail => game.trail;
        protected Settings prefs => game.prefs;
        protected int purse => game.book.wallet;
        // Seconds since this screen appeared.
        protected float Age => Time.unscaledTime - game.shownAt;
        protected void Panel(float x, float y, float w, float h, Color c) => game.ui.Panel(x, y, w, h, c);
        protected void Text(string s, float x, float y, float w, float h, int size, Color c,
                            TextAnchor align = TextAnchor.MiddleCenter) => game.ui.Text(s, x, y, w, h, size, c, align);
        protected bool Btn(string s, float x, float y, float w, float h, bool hot = false) => game.ui.Btn(s, x, y, w, h, hot);
        // Called when the screen becomes active.
        public virtual void Enter() { }
        public abstract void Draw(float H);
        // Android back or Escape. Menus return to the trail by default.
        public virtual void Escape() => game.HomeMenu();
        public virtual void Dispose() { }
    }
}
}
