using AutoPOE.Logic;
using ExileCore;
using ExileCore.PoEMemory.Components;
using ExileCore.PoEMemory.Elements;
using ExileCore.Shared.Enums;
using ExileCore.Shared.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AutoPOE.Logic.Actions
{
    public class StoreItemsAction : IAction
    {
        private Navigation.Path? _currentPath;

        // =============================
        // PAUSE CONTROL
        // =============================
        private bool _pauseTriggered = false;

        public StoreItemsAction()
        {
            if (SimulacrumState.StashPosition == null)
                return;

            _currentPath = Core.Map.FindPath(
                Core.GameController.Player.GridPosNum,
                SimulacrumState.StashPosition.Value);
        }

        // =============================
        // EQUIPMENT SLOT POSITIONS
        // =============================
        private static readonly Dictionary<InventorySlotE, Vector2> EquipmentSlotPositions =
            new Dictionary<InventorySlotE, Vector2>
        {
            { InventorySlotE.BodyArmour1, new Vector2(1587, 296) },
            { InventorySlotE.Weapon1,     new Vector2(1369, 233) },
            { InventorySlotE.Offhand1,    new Vector2(1784, 232) },
            { InventorySlotE.Helm1,       new Vector2(1585, 165) },
            { InventorySlotE.Amulet1,     new Vector2(1690, 245) },
            { InventorySlotE.Ring1,       new Vector2(1480, 300) },
            { InventorySlotE.Ring2,       new Vector2(1687, 306) },
            { InventorySlotE.Gloves1,     new Vector2(1453, 398) },
            { InventorySlotE.Boots1,      new Vector2(1719, 391) },
            { InventorySlotE.Belt1,       new Vector2(1584, 421) }
        };

        // =============================
        // MAIN TICK
        // =============================
        public async Task<ActionResultType> Tick()
        {
            // ❗ Global pause check
            if (Core.AreActionsPaused && !_pauseTriggered)
                return ActionResultType.Running;

            if (SimulacrumState.StoreItemAttemptCount > 100)
            {
                Core.IsBotRunning = false;
                return ActionResultType.Exception;
            }

            if (SimulacrumState.StashPosition == null)
                return ActionResultType.Exception;

            // =============================
            // FINISHED CHECK
            // =============================
            if (IsFinished)
            {
                await Controls.ClosePanels();
                return ActionResultType.Success;
            }

            // =============================
            // MOVE TO STASH
            // =============================
            if (_currentPath != null && !_currentPath.IsFinished)
            {
                await _currentPath.FollowPath();
                return ActionResultType.Running;
            }

            var playerPos = Core.GameController.Player.GridPosNum;
            if (playerPos.Distance(SimulacrumState.StashPosition.Value) >
                Core.Settings.NodeSize * 2)
            {
                _currentPath = Core.Map.FindPath(
                    playerPos,
                    SimulacrumState.StashPosition.Value);
                return ActionResultType.Running;
            }

            // =============================
            // OPEN STASH
            // =============================
            if (!IsStashOpen)
            {
                var stashObj = Core.GameController.EntityListWrapper
                    .OnlyValidEntities
                    .FirstOrDefault(e =>
                        e.Metadata.Contains("Metadata/MiscellaneousObjects/Stash"));

                if (stashObj == null)
                    return ActionResultType.Exception;

                await Controls.ClickScreenPos(
                    Controls.GetScreenByGridPos(stashObj.GridPosNum));

                await Task.Delay(300);
                return ActionResultType.Running;
            }

            // =============================
            // APPLY INCUBATORS
            // =============================
            if (Core.Settings.UseIncubators)
            {
                while (await ApplyAnyIncubator())
                {
                    await Task.Delay(400);
                }
            }

            // =============================
            // STORE ITEMS (F3 MACRO)
            // =============================
            DebugWindow.LogMsg($"Started");
            
            await Task.Delay(1000);

            Input.KeyDown(Keys.F3);
            await Task.Delay(30);
            Input.KeyUp(Keys.F3);
            
            if (!_pauseTriggered)
            {
                _pauseTriggered = true;

                // 🔴 PAUSE ALL OTHER ACTIONS FOR 10s
                Core.PauseAllActionsUntil = DateTime.Now.AddSeconds(7);
                //try
                //{
                Input.KeyDown(Keys.F3);
                await Task.Delay(30);
                //}
                //finally
                //{
                Input.KeyUp(Keys.F3);
            }
            return ActionResultType.Running;
            DebugWindow.LogMsg($"Storing Done");
        }

        // =============================
        // HELPERS
        // =============================
        private bool IsFinished =>
            Core.GameController.IngameState
                .Data.ServerData.PlayerInventories[0]
                .Inventory.InventorySlotItems.Count == 0
            && (!Core.Settings.UseIncubators
                || FindEmptyEquipmentSlot() == null
                || FindIncubatorInStash() == null);

        private bool IsStashOpen =>
            Core.GameController.IngameState
                .IngameUi.StashElement.IsVisible;

        private async Task<bool> ApplyAnyIncubator()
        {
            var incubator = FindIncubatorInStash();
            var targetSlot = FindEmptyEquipmentSlot();

            if (incubator == null || targetSlot == null)
                return false;

            await Controls.ClickScreenPos(incubator.Value, false, true);

            if (!await WaitForCursorState(MouseActionType.UseItem, 2000))
                return false;

            await Controls.ClickScreenPos(
                EquipmentSlotPositions[targetSlot.Value]);

            if (!await WaitForCursorState(MouseActionType.Free, 2000))
                return false;

            return true;
        }

        private async Task<bool> WaitForCursorState(
            MouseActionType expected,
            int timeoutMs)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                if (Core.GameController.IngameState
                        .IngameUi.Cursor.Action == expected)
                    return true;

                await Task.Delay(Core.Settings.ActionFrequency);
            }
            return false;
        }

        private InventorySlotE? FindEmptyEquipmentSlot()
        {
            var equipment = Core.GameController.IngameState.ServerData
                .PlayerInventories
                .Where(inv =>
                    inv.Inventory.InventSlot >= InventorySlotE.BodyArmour1 &&
                    inv.Inventory.InventSlot <= InventorySlotE.Belt1 &&
                    inv.Inventory.Items.Count == 1)
                .Select(inv => inv.Inventory);

            foreach (var equip in equipment)
            {
                var incubatorName = equip.Items.FirstOrDefault()
                    ?.GetComponent<Mods>()?.IncubatorName;

                if (string.IsNullOrEmpty(incubatorName))
                    return equip.InventSlot;
            }

            return null;
        }

        private Vector2? FindIncubatorInStash()
        {
            var center = Core.GameController.IngameState
                .IngameUi.StashElement.VisibleStash?
                .VisibleInventoryItems
                .FirstOrDefault(item =>
                    item.Entity.Path.Contains("/CurrencyIncubation"))
                ?.GetClientRect().Center;

            return center == null
                ? null
                : new Vector2(center.Value.X, center.Value.Y);
        }

        public void Render()
        {
            // Optional: render pause countdown elsewhere (Main.Render)
        }
    }
}
