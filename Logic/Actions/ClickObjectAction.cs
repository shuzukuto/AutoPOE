using ExileCore.Shared.Helpers;
using System;
using System.Numerics;
using AutoPOE.Logic;
using System.Threading.Tasks;
using ExileCore.Shared.Enums;
using System.Linq;
using ExileCore;
using ExileCore.PoEMemory.MemoryObjects;

namespace AutoPOE.Logic.Actions
{
    public class ClickObjectAction : IAction
    {

        public ClickObjectAction(Entity ClickTarget)
        {
            clickTarget = ClickTarget;

            if (ClickTarget.GridPosNum.Distance(Core.GameController.Player.GridPosNum) > Core.Settings.NodeSize * 2)
                _currentPath = Core.Map.FindPath(Core.GameController.Player.GridPosNum, ClickTarget.GridPosNum);

        }
        private Random _random = new Random();
        private Navigation.Path? _currentPath;
        Entity clickTarget;

        public async Task<ActionResultType> Tick()
        {

            if (Core.GameController.Player.GridPosNum.Distance(clickTarget.GridPosNum) < Core.Settings.NodeSize * 2)
            {
                await Controls.ClickScreenPos(Controls.GetScreenByWorldPos(clickTarget.BoundsCenterPosNum));
                return ActionResultType.Success;
            }

            await _currentPath.FollowPath();
            return ActionResultType.Running;
        }

        public void Render()
        {
            _currentPath?.Render();
        }
    }
}