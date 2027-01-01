using System;
using System.Collections.Generic;
using System.Text;
using MapEdit;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectTower;
using ProjectTower.config;
using ProjectTower.gamestate;
using ProjectTower.hud;
using ProjectTower.menu.levels;
using ProjectTower.player;

namespace SaS1VanitySlots
{
    internal sealed class LevelVanity : MenuLevel
    {
        private enum Mode
        {
            SlotList,
            ItemPicker
        }

        private const float BasePanelWidth = 640f;
        private const float BasePanelHeight = 520f;
        private const float BaseRowHeight = 40f;
        private const float BaseTop = 72f;
        private const float BaseBottom = 70f;

        // Small menu heights are raised until this many rows fit.
        private const int MinVisibleRows = 3;

        private Mode _mode = Mode.SlotList;
        private Player _player;
        private bool _useGlobal;
        private int _selectedSlot;
        private int _selectedItem;
        private int _scroll;
        private int _visibleRows = 1;
        private int _lastInputFrame = -1;
        private bool _nakedHeldLastFrame;
        private Vector2 _lastMousePos;
        private List<int> _candidates;
        private readonly List<ItemHit> _hits = new List<ItemHit>();

        private struct ItemHit
        {
            public int Index;
            public Rectangle Rect;
        }

        internal LevelVanity()
        {
            item = new MenuItem[0];
            hijackDraw = true;
            showParent = -1;
        }

        internal void Prepare(Player player, int parentLevel, bool useGlobal)
        {
            _player = player;
            _useGlobal = useGlobal;
            showParent = parentLevel;
            _mode = Mode.SlotList;
            _selectedSlot = 0;
            _selectedItem = 0;
            _scroll = 0;
            _lastInputFrame = -1;
            _nakedHeldLastFrame = false;
            _lastMousePos = default;
            _candidates = null;
            _hits.Clear();
        }

        public override void Update(Player p, int id)
        {
            if (p.menuMgr.curLev == id)
            {
                if (showParent > -1)
                    p.menuMgr.menuLevel[showParent].alpha = 1f;

                switch (p.menuMgr.transMode)
                {
                    case 0:
                        alpha = 1f;
                        break;
                    case 1:
                    case 3:
                        alpha = 1f - p.menuMgr.transFrame;
                        break;
                    case 2:
                    case 4:
                        alpha = p.menuMgr.transFrame;
                        return;
                    default:
                        return;
                }
            }
            else
            {
                alpha = 0f;
                return;
            }

            if (HUD.IsDialogActive(p))
                return;
            if (MenuClock.Frame == _lastInputFrame)
                return;
            _lastInputFrame = MenuClock.Frame;
            if (p.menuMgr.transMode != 0)
                return;

            _player = p;
            HandleInput(p);
        }

        private bool CanEditCurrent
        {
            get
            {
                if (_player == null || SaS1VanitySlots.Instance == null)
                    return false;
                VanityPlayer vanity = SaS1VanitySlots.Instance.GetPlayer(_player.ID);
                return vanity != null && vanity.CanEdit(_player.dataIdx, _useGlobal);
            }
        }

        private void HandleInput(Player p)
        {
            if (!CanEditCurrent)
            {
                if (p.keyBCancel)
                    Close(p);
                return;
            }

            if (HandleMouseInput(p))
                return;

            if (_mode == Mode.ItemPicker && (_candidates == null || _candidates.Count == 0))
            {
                if (p.keyBCancel || p.keyAccept)
                {
                    PlayCancelSound();
                    ReturnToSlotList();
                }
                return;
            }

            int count = CurrentCount;
            if (p.keyUp || p.keyDown)
            {
                if (_mode == Mode.SlotList)
                {
                    if (!StepSelection(ref _selectedSlot, count, p.keyUp))
                        return;
                }
                else
                {
                    if (!StepSelection(ref _selectedItem, count, p.keyUp))
                        return;
                }

                MenuSound.PlaySelect();
                EnsureVisible();
                return;
            }

            if (p.keyBCancel)
            {
                if (_mode == Mode.ItemPicker)
                {
                    PlayCancelSound();
                    ReturnToSlotList();
                }
                else
                {
                    Close(p);
                }
                return;
            }

            if (p.keyXInfo)
            {
                ClearCurrent();
                if (_mode == Mode.ItemPicker)
                    ReturnToSlotList();
                return;
            }

            if (SaS1VanitySlots.NakedKeybind != null)
            {
                KeyboardState keyboard = GlobalInputMgr.ks;
                bool held = SaS1VanitySlots.NakedKeybind.Held(keyboard, GetPlayerGamePad(p));
                if (held)
                {
                    if (!_nakedHeldLastFrame)
                    {
                        ToggleNakedCurrent();
                        _nakedHeldLastFrame = true;
                    }
                    return;
                }

                _nakedHeldLastFrame = false;
            }

            if (!p.keyAccept)
                return;

            if (_mode == Mode.SlotList)
            {
                OpenPicker();
            }
            else
            {
                SelectItem();
            }
        }

        private int CurrentCount => _mode == Mode.ItemPicker
            ? (_candidates != null ? _candidates.Count : 0)
            : VanitySlots.SlotNames.Length;

        private int CurrentSlot => _selectedSlot;

        private void OpenPicker()
        {
            int current = GetValue(CurrentSlot, out _);
            bool showAll = SaS1VanitySlots.ShowAllItems == null || SaS1VanitySlots.ShowAllItems.Value;
            _candidates = VanityCatalog.BuildCandidates(CurrentSlot, _player, current, showAll);
            _selectedItem = 0;
            if (_candidates.Count > 0 && current >= 0)
            {
                int index = _candidates.IndexOf(current);
                if (index >= 0)
                    _selectedItem = index;
            }

            _mode = Mode.ItemPicker;
            _scroll = 0;
            MenuSound.PlayAccept();
        }

        private void SelectItem()
        {
            if (_candidates == null || _candidates.Count == 0)
                return;

            SetValue(CurrentSlot, _candidates[_selectedItem]);
            MenuSound.PlayAccept();
            ReturnToSlotList();
        }

        private void ReturnToSlotList()
        {
            _mode = Mode.SlotList;
            _scroll = 0;
        }

        private void ClearCurrent()
        {
            Clear(CurrentSlot);
            MenuSound.PlaySelect();
        }

        private void ToggleNakedCurrent()
        {
            ToggleNaked(CurrentSlot);
            MenuSound.PlaySelect();
        }

        private static void PlayCancelSound()
        {
            // PlayerInv.Update already plays the cancel sound for gameplay menus.
            if (GameStateManager.gameState != 1)
                MenuSound.PlayCancel();
        }

        private void Close(Player p)
        {
            if (GameStateManager.gameState != 1)
                MenuSound.PlayCancel();

            int parent = showParent;
            if (parent >= 0 && parent < p.menuMgr.menuLevel.Length)
                p.menuMgr.DoLevelTrans(parent);
        }

        private int GetValue(int slot, out bool fromGlobal)
        {
            fromGlobal = true;
            if (_player == null)
                return VanitySlots.NoneValue;

            VanityPlayer vanity = SaS1VanitySlots.Instance.GetPlayer(_player.ID);
            if (vanity == null)
                return VanitySlots.NoneValue;

            return vanity.GetValue(slot, _player.dataIdx, _useGlobal, out fromGlobal);
        }

        private void SetValue(int slot, int value)
        {
            if (_player == null)
                return;

            VanityPlayer vanity = SaS1VanitySlots.Instance.GetPlayer(_player.ID);
            vanity?.SetValue(slot, _player.dataIdx, _useGlobal, value);
        }

        private void Clear(int slot)
        {
            if (_player == null)
                return;

            VanityPlayer vanity = SaS1VanitySlots.Instance.GetPlayer(_player.ID);
            vanity?.Clear(slot, _player.dataIdx, _useGlobal);
        }

        private void ToggleNaked(int slot)
        {
            if (_player == null)
                return;

            VanityPlayer vanity = SaS1VanitySlots.Instance.GetPlayer(_player.ID);
            vanity?.ToggleNaked(slot, _player.dataIdx, _useGlobal);
        }

        private bool HandleMouseInput(Player p)
        {
            if (p.ID != GameStateManager.mainPlayerIdx || !MouseMgr.isActive)
                return false;

            Vector2 mouse = MouseMgr.mLoc;
            bool moved = mouse != _lastMousePos;
            _lastMousePos = mouse;
            bool leftClick = MouseMgr.isClick;
            bool rightClick = MouseMgr.isRightClick;

            if (MouseMgr.isScrollUp > 0f || MouseMgr.isScrollDown > 0f)
            {
                bool up = MouseMgr.isScrollUp > 0f;
                MouseMgr.isScrollUp = 0f;
                MouseMgr.isScrollDown = 0f;

                int count = CurrentCount;
                if (count <= 0)
                    return true;

                if (_mode == Mode.SlotList)
                {
                    if (StepSelection(ref _selectedSlot, count, up))
                        MenuSound.PlaySelect();
                }
                else
                {
                    if (StepSelection(ref _selectedItem, count, up))
                        MenuSound.PlaySelect();
                }

                EnsureVisible();
                return true;
            }

            foreach (ItemHit hit in _hits)
            {
                if (!PointInRect(mouse, hit.Rect))
                    continue;

                if (moved)
                {
                    if (_mode == Mode.SlotList && hit.Index != _selectedSlot)
                    {
                        _selectedSlot = hit.Index;
                        MenuSound.PlaySelect();
                    }
                    else if (_mode == Mode.ItemPicker && hit.Index != _selectedItem)
                    {
                        _selectedItem = hit.Index;
                        MenuSound.PlaySelect();
                    }
                }

                if (!leftClick && !rightClick)
                    return false;

                if (leftClick)
                    MouseMgr.isClick = false;
                if (rightClick)
                    MouseMgr.isRightClick = false;

                if (_mode == Mode.ItemPicker)
                {
                    if (leftClick)
                    {
                        _selectedItem = hit.Index;
                        SelectItem();
                    }
                    else
                    {
                        ClearCurrent();
                        ReturnToSlotList();
                    }
                }
                else
                {
                    _selectedSlot = hit.Index;
                    if (leftClick)
                        OpenPicker();
                    else
                        ClearCurrent();
                }

                return true;
            }

            return false;
        }

        private static bool PointInRect(Vector2 point, Rectangle rect)
        {
            return point.X > rect.X && point.X < rect.Right && point.Y > rect.Y && point.Y < rect.Bottom;
        }

        private void EnsureVisible()
        {
            int count = CurrentCount;
            if (count == 0)
            {
                _scroll = 0;
                return;
            }

            int selected = _mode == Mode.ItemPicker ? _selectedItem : _selectedSlot;
            if (selected < _scroll)
                _scroll = selected;
            if (selected >= _scroll + _visibleRows)
                _scroll = selected - _visibleRows + 1;

            int maxScroll = Math.Max(0, count - _visibleRows);
            if (_scroll > maxScroll)
                _scroll = maxScroll;
            if (_scroll < 0)
                _scroll = 0;
        }

        private static bool StepSelection(ref int index, int count, bool up)
        {
            if (count <= 0)
                return false;

            if (up)
            {
                if (index > 0)
                    index--;
                else if (SaS1VanitySlots.WrapUp != null && SaS1VanitySlots.WrapUp.Value)
                    index = count - 1;
                else
                    return false;
            }
            else
            {
                if (index < count - 1)
                    index++;
                else if (SaS1VanitySlots.WrapDown != null && SaS1VanitySlots.WrapDown.Value)
                    index = 0;
                else
                    return false;
            }

            return true;
        }

        private static GamePadState GetPlayerGamePad(Player p)
        {
            int index = p.gamepadIdx;
            if (index < 0 || index > 3)
                index = 0;
            return GamePad.GetState((PlayerIndex)index);
        }

        public override void Draw(Player p, float scale, Rectangle dRect)
        {
            if (alpha <= 0f)
                return;

            Rectangle panel = GetPanelRect(dRect, out float s);
            if (panel.Width < 200 || panel.Height < 150)
                return;

            SpriteTools.sprite.Draw(Game1.nullTex, panel, new Color(0.02f, 0.02f, 0.03f, 0.94f * alpha));
            InterfaceRender.DrawRect(panel, alpha, 1);

            string title = !CanEditCurrent
                ? "Vanity - No Character"
                : _mode == Mode.ItemPicker
                    ? "Vanity - Pick Item"
                    : _useGlobal ? "Vanity - Global" : "Vanity - Character";
            Text.DrawText(new StringBuilder(title), new Vector2(panel.Center.X, panel.Y + 34f * s),
                new Color(1f, 0.9f, 0.4f, alpha), 0.7f * s, 1, panel.Width - 20f * s, p, 0);

            int listTop = panel.Y + (int)(BaseTop * s);
            int listBottom = panel.Bottom - (int)(BaseBottom * s);
            int rowHeight = Math.Max(14, (int)(BaseRowHeight * s));
            int listHeight = Math.Max(0, listBottom - listTop);
            _visibleRows = Math.Max(1, listHeight / rowHeight);

            int count = CurrentCount;
            int maxScroll = Math.Max(0, count - _visibleRows);
            if (_scroll > maxScroll)
                _scroll = maxScroll;
            if (_scroll < 0)
                _scroll = 0;

            _hits.Clear();
            int rowWidth = panel.Width - (int)(24f * s);
            int rowX = panel.X + (int)(12f * s);

            if (count == 0)
            {
                Text.DrawText(new StringBuilder("No items found for this slot."),
                    new Vector2(panel.Center.X, listTop + 20f * s),
                    new Color(0.7f, 0.7f, 0.7f, alpha), 0.55f * s, 1, rowWidth, p, 0);
            }
            else
            {
                for (int i = _scroll; i < count && i < _scroll + _visibleRows; i++)
                {
                    int rowY = listTop + (i - _scroll) * rowHeight;
                    var row = new Rectangle(rowX, rowY, rowWidth, rowHeight);
                    _hits.Add(new ItemHit { Index = i, Rect = row });

                    bool selected = _mode == Mode.ItemPicker ? i == _selectedItem : i == _selectedSlot;
                    if (selected)
                    {
                        SpriteTools.sprite.Draw(Game1.nullTex, row, new Color(0.95f, 0.85f, 0.55f, 0.16f * alpha));
                        InterfaceRender.DrawRect(row, 0.8f * alpha, 1);
                    }

                    Color color = selected
                        ? new Color(1f, 0.9f, 0.4f, alpha)
                        : new Color(0.88f, 0.88f, 0.88f, alpha);
                    float textY = row.Y + row.Height * 0.5f;
                    float textSize = 0.55f * s;

                    if (_mode == Mode.SlotList)
                    {
                        Text.DrawText(new StringBuilder(VanitySlots.SlotNames[i]),
                            new Vector2(row.X + 8f * s, textY), color, textSize, 0, row.Width * 0.45f, p, 0);
                        Text.DrawText(new StringBuilder(FormatSlotValue(i)),
                            new Vector2(row.Right - 8f * s, textY), color, textSize, 2,
                            row.Width * 0.52f, p, 0);
                    }
                    else
                    {
                        int catalogIdx = _candidates[i];
                        Text.DrawText(new StringBuilder(VanityCatalog.DisplayName(catalogIdx)),
                            new Vector2(row.X + 8f * s, textY), color, textSize, 0,
                            row.Width - 16f * s, p, 0);
                    }
                }

                if (count > _visibleRows)
                {
                    int trackX = panel.Right - (int)(8f * s);
                    int thumbHeight = Math.Max(8, listHeight * _visibleRows / count);
                    int thumbY = listTop + (listHeight - thumbHeight) * _scroll /
                        Math.Max(1, count - _visibleRows);
                    SpriteTools.sprite.Draw(Game1.nullTex,
                        new Rectangle(trackX, thumbY, Math.Max(2, (int)(3f * s)), thumbHeight),
                        new Color(1f, 1f, 1f, 0.35f * alpha));
                }
            }

            DrawFooter(p, panel, s);
        }

        private string FormatSlotValue(int slot)
        {
            int value = GetValue(slot, out bool fromGlobal);
            bool showInherited = !_useGlobal;
            return VanityCatalog.FormatValue(slot, value, showInherited && fromGlobal);
        }

        /// <summary>
        ///     The panel and the scale of its text and spacing.
        ///     The width and height options only change the panel.
        /// </summary>
        private static Rectangle GetPanelRect(Rectangle dRect, out float s)
        {
            if (dRect.Width > 0 && dRect.Height > 0)
            {
                s = Math.Max(0.5f, dRect.Height / BasePanelHeight);
                return dRect;
            }

            float hd = ScrollManager.GetHdFactor();
            float maxWidth = ScrollManager.screenSize.X - 40f;
            float maxHeight = ScrollManager.screenSize.Y - 40f;
            float defaultHeight = BasePanelHeight * hd;
            s = Math.Max(0.5f, Math.Min(defaultHeight, maxHeight) / BasePanelHeight);

            float minHeight = (BaseTop + BaseBottom + MinVisibleRows * BaseRowHeight) * s;
            float width = Math.Min(maxWidth, BasePanelWidth * hd * SaS1VanitySlots.MenuWidth.Value);
            float height = Math.Min(maxHeight,
                Math.Max(minHeight, defaultHeight * SaS1VanitySlots.MenuHeight.Value));

            int x = (int)((ScrollManager.screenSize.X - width) / 2f);
            int y = (int)((ScrollManager.screenSize.Y - height) / 2f);
            return new Rectangle(x, y, (int)width, (int)height);
        }

        private void DrawFooter(Player p, Rectangle panel, float s)
        {
            var top = new StringBuilder();
            var bottom = new StringBuilder();
            bool keyboard = IsKeyboardActive(p);
            int centerY = panel.Bottom - (int)(46f * s);

            if (_mode == Mode.ItemPicker)
            {
                top.Append(keyboard
                    ? "Enter: Pick   Backspace: Reset"
                    : "A: Pick   X: Reset");
            }
            else
            {
                string naked = SaS1VanitySlots.NakedKeybind != null
                    ? SaS1VanitySlots.NakedKeybind.DisplayString()
                    : "N";
                top.Append(keyboard
                    ? "Enter: Pick Item   Backspace: Reset   "
                    : "A: Pick Item   X: Reset   ");
                top.Append(naked + ": Naked");
            }

            bottom.Append(keyboard ? "Esc: Back" : "B: Back");

            Text.DrawText(top, new Vector2(panel.Center.X, centerY),
                new Color(0.68f, 0.68f, 0.68f, alpha), 0.5f * s, 1, panel.Width - 16f * s, p, 0);
            Text.DrawText(bottom, new Vector2(panel.Center.X, centerY + 24f * s),
                new Color(0.68f, 0.68f, 0.68f, alpha), 0.5f * s, 1, panel.Width - 16f * s, p, 0);
        }

        private static bool IsKeyboardActive(Player p)
        {
            if (p == null || p.ID < 0 || InputMgr.inputProfile == null ||
                p.ID >= InputMgr.inputProfile.Length || InputMgr.inputProfile[p.ID] == null)
                return false;

            return InputMgr.inputProfile[p.ID].keyMouseEnable;
        }
    }
}
