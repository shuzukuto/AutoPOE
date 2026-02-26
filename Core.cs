using AutoPOE.Logic.Actions;
using AutoPOE.Navigation;
using ExileCore;
using System;
using Graphics = ExileCore.Graphics;

namespace AutoPOE
{
    public static class Core
    {
        // =============================
        // BOT STATE
        // =============================
        public static bool IsBotRunning = false;

        // =============================
        // ACTION TIMING
        // =============================
        private static DateTime _nextAction = DateTime.Now;

        // =============================
        // GLOBAL PAUSE SYSTEM (NEW)
        // =============================
        /// <summary>
        /// All actions are paused until this time.
        /// </summary>
        public static DateTime PauseAllActionsUntil = DateTime.MinValue;

        /// <summary>
        /// Returns true if actions are currently paused.
        /// </summary>
        public static bool AreActionsPaused =>
            DateTime.Now < PauseAllActionsUntil;

        /// <summary>
        /// Remaining pause time in seconds (for overlay rendering).
        /// </summary>
        public static double PauseRemainingSeconds =>
            AreActionsPaused
                ? Math.Max(0, (PauseAllActionsUntil - DateTime.Now).TotalSeconds)
                : 0;

        // =============================
        // CORE REFERENCES
        // =============================
        public static GameController GameController { get; private set; }
        public static Settings Settings { get; private set; }
        public static Graphics Graphics { get; private set; }
        public static Main Plugin { get; private set; }
        public static Map Map { get; private set; }

        // =============================
        // OTHER SHARED STATE
        // =============================
        public static bool HasIncubators = false;

        // =============================
        // INITIALIZATION
        // =============================
        /// <summary>
        /// Initializes the core components. Called once when the plugin starts.
        /// </summary>
        public static void Initialize(
            GameController controller,
            Settings settings,
            Graphics graphics,
            Main plugin)
        {
            GameController = controller;
            Settings = settings;
            Graphics = graphics;
            Plugin = plugin;

            AreaChanged();
        }

        // =============================
        // ACTION RATE LIMITING
        // =============================
        /// <summary>
        /// Returns true if an action can be executed (frequency + pause aware).
        /// </summary>
        public static bool CanUseAction =>
            !AreActionsPaused &&
            DateTime.Now > _nextAction;

        /// <summary>
        /// Call after an action is executed to apply ActionFrequency delay.
        /// </summary>
        public static void ActionPerformed()
        {
            _nextAction = DateTime.Now.AddMilliseconds(Settings.ActionFrequency);
        }

        // =============================
        // MAP / AREA
        // =============================
        public static void AreaChanged()
        {
            Map = new Map();
        }
    }
}
