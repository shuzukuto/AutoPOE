﻿using AutoPOE.Logic;
using AutoPOE.Logic.Sequences;
using ExileCore;
using ExileCore.PoEMemory;
using ExileCore.PoEMemory.Components;
using ExileCore.PoEMemory.Elements.InventoryElements;
using ExileCore.PoEMemory.MemoryObjects;
using ExileCore.Shared.Helpers;
using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using SharpDX;

namespace AutoPOE
{
    public class Main : BaseSettingsPlugin<Settings>
    {
        private bool _wasInSimulacrum = false;
        private ISequence? _sequence;

        private ISequence _scarabTraderSequence = new ScarabTraderSequence();
        private ISequence _debugSequence = new DebugSequence();
        
        public override bool Initialise()
        {
            this.Name = "Auto POE";

            Core.Initialize(GameController, Settings, Graphics, this);

            _sequence = new SimulacrumSequence();

            Settings.ConfigureSkills();
            return base.Initialise();
        }

        public override Job Tick()
        {
            if (!Core.IsBotRunning || !Settings.Enable || !GameController.InGame)
                return base.Tick();

            if (GameController.IsLoading)
                return base.Tick();

            if (Core.CanUseAction)
            {
                switch (Core.Settings.FarmMethod)
                {
                    case "Simulacrum":
                        _sequence?.Tick();
                        break;
                    case "ScarabTrader":
                        _scarabTraderSequence?.Tick();
                        break;
                    case "Debug":
                        _debugSequence?.Tick();
                        break;
                }
            }

            return base.Tick();
        }

        public override void Render()
        {
            if (!Settings.Enable || !GameController.InGame || GameController.IngameState.Data == null)
                return;

            if (Settings.StartBot.PressedOnce())
            {
                _scarabTraderSequence = new ScarabTraderSequence();
                Core.IsBotRunning = !Core.IsBotRunning;
            }

            switch (Core.Settings.FarmMethod)
            {
                case "Simulacrum":
                    _sequence?.Render();
                    break;
                case "ScarabTrader":
                    _scarabTraderSequence?.Render();
                    break;
                case "Debug":
                    _debugSequence?.Render();
                    break;
            }

            var drawPos = new System.Numerics.Vector2(30, 410);

            if (Core.Settings.FarmMethod == "Simulacrum")
            {
                if (!GameController.Area.CurrentArea.IsHideout)
                {
                    Graphics.DrawText($"Current Wave: {SimulacrumState.CurrentWave} / 15", drawPos, SharpDX.Color.White);
                    drawPos.Y += 20;
                    Graphics.DrawText($"Current Duration: {SimulacrumState.CurrentRunDuration:mm\\:ss}", drawPos, SharpDX.Color.White);
                    drawPos.Y += 20;
                }

                Graphics.DrawText($"Total Runs: {SimulacrumState.TotalRunsCompleted}", drawPos, SharpDX.Color.White);
                drawPos.Y += 20;
                Graphics.DrawText($"Avg. Time: {TimeSpan.FromSeconds(SimulacrumState.AverageTimePerRun):mm\\:ss}", drawPos, SharpDX.Color.White);
            }
            
            // HIỂN THỊ TOẠ ĐỘ NHÂN VẬT
            // ============================
            var player = GameController.Player;
            if (player != null)
            {
                var pos = player.GridPosNum;
                drawPos.Y += 20;
                Graphics.DrawText($"Player: X={pos.X:0.0}  Y={pos.Y:0.0}", drawPos, SharpDX.Color.Yellow);
                drawPos.Y += 20;
            }

            // ============================
            // HIỂN THỊ MONOLITH / PORTAL / STASH
            // ============================
            if (SimulacrumState.MonolithPosition.HasValue)
            {
                var mono = SimulacrumState.MonolithPosition.Value;
                Graphics.DrawText($"Monolith: X={mono.X:0.0}  Y={mono.Y:0.0}", drawPos, SharpDX.Color.LimeGreen);
                drawPos.Y += 20;
            }

            if (SimulacrumState.PortalPosition.HasValue)
            {
                var portal = SimulacrumState.PortalPosition.Value;
                Graphics.DrawText($"Portal: X={portal.X:0.0}  Y={portal.Y:0.0}", drawPos, SharpDX.Color.Cyan);
                drawPos.Y += 20;
            }

            if (SimulacrumState.StashPosition.HasValue)
            {
                var stash = SimulacrumState.StashPosition.Value;
                Graphics.DrawText($"Stash: X={stash.X:0.0}  Y={stash.Y:0.0}", drawPos, SharpDX.Color.Orange);
                drawPos.Y += 20;
            }
            
            // ============================
            // HIỂN THỊ TOẠ ĐỘ CON TRỎ CHUỘT
            // ============================
            try
            {
                // Get cursor position - Use System.Windows.Forms Control class
                var cursorPos = Control.MousePosition;
                var windowOffset = GameController.Window.GetWindowRectangleTimeCache.TopLeft;
                var relativePos = new System.Drawing.Point(cursorPos.X - (int)windowOffset.X, cursorPos.Y - (int)windowOffset.Y);
                
                // Draw cursor coordinates
                drawPos.Y += 20;
                Graphics.DrawText($"Mouse: ({cursorPos.X}, {cursorPos.Y})", drawPos, SharpDX.Color.Magenta);
                drawPos.Y += 20;
                Graphics.DrawText($"Rel: ({relativePos.X}, {relativePos.Y})", drawPos, SharpDX.Color.Magenta);
                drawPos.Y += 20;
                
                // Optional: Check if over specific UI elements
                var stashElement = GameController.IngameState?.IngameUi?.StashElement;
                if (stashElement != null && stashElement.IsVisible)
                {
                    var stashRect = stashElement.GetClientRectCache;
                    bool overStash = stashRect.Contains(new SharpDX.Vector2(relativePos.X, relativePos.Y));
                    if (overStash)
                    {
                        Graphics.DrawText($"Over Stash: Yes", drawPos, SharpDX.Color.Green);
                        drawPos.Y += 20;
                    }
                }
            }
            catch (Exception ex)
            {
                // Silent fail for cursor display
                drawPos.Y += 20;
                Graphics.DrawText($"Mouse Error: {ex.Message}", drawPos, SharpDX.Color.Red);
                drawPos.Y += 20;
            }
        }
        
        async public override void AreaChange(AreaInstance area)
        {
            var isInSimulacrum = !area.IsHideout;
            if (_wasInSimulacrum && !isInSimulacrum)
                SimulacrumState.RecordRun(SimulacrumState.CurrentWave, SimulacrumState.CurrentRunDuration.TotalSeconds);
            _wasInSimulacrum = isInSimulacrum;

            Core.AreaChanged();
            SimulacrumState.AreaChanged();
            Settings.ConfigureSkills();

            // Bring window to front after area change
            await Task.Delay(100);
            Controls.BringGameWindowToFront();
        }
    }
}