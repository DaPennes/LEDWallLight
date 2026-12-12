using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace LEDWallLight
{
    public class Building_LEDWallLight : Building
    {
        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            Map map = this.Map;
            base.DeSpawn(mode);
            if (map != null)
            {
                NotifyNeighbors(map);
            }
        }

        public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
        {
            Map map = this.Map;
            base.Destroy(mode);
            if (map != null)
            {
                NotifyNeighbors(map);
            }
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos())
            {
                yield return gizmo;
            }

            if (DebugSettings.godMode)
            {
                yield return new Command_Action
                {
                    defaultLabel = "DEV: Notify neighbors",
                    action = () => NotifyNeighbors(this.Map)
                };
            }
        }

        private void NotifyNeighbors(Map map)
        {
            foreach (IntVec3 cell in GenAdj.CellsAdjacentCardinal(this))
            {
                Building_LEDWallLight neighbor = cell.GetFirstThing<Building_LEDWallLight>(map);
                if (neighbor != null)
                {
                    neighbor.Map?.mapDrawer?.MapMeshDirty(cell, MapMeshFlagDefOf.Things);
                }
            }
        }

        public override string GetInspectString()
        {
            string text = base.GetInspectString();
            CompPowerTrader powerComp = this.GetComp<CompPowerTrader>();
            if (powerComp != null)
            {
                text += "\n" + "PowerConsumption".Translate() + ": " + (0.1f).ToString("0.#") + " W";
            }
            return text;
        }
    }

    public class PlaceWorker_LEDWallLight : PlaceWorker
    {
        public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing thingToIgnore = null, Thing thing = null)
        {
            if (!BasePlacementValid(loc, rot, map, thingToIgnore))
            {
                return "MustPlaceOnWall".Translate();
            }

            Building_LEDWallLight existing = loc.GetFirstThing<Building_LEDWallLight>(map);
            if (existing != null && existing != thingToIgnore)
            {
                return "SpaceAlreadyOccupied".Translate();
            }

            return true;
        }

        private bool BasePlacementValid(IntVec3 loc, Rot4 rot, Map map, Thing thingToIgnore)
        {
            if (!loc.InBounds(map))
                return false;

            IntVec3 wallCell = loc + rot.FacingCell;
            if (!wallCell.InBounds(map))
                return false;

            Building wall = wallCell.GetEdifice(map);
            if (wall == null)
                return false;

            if (!wall.def.building.isWall && !wall.def.building.supportsWallAttachments)
                return false;

            if (wall.def.passability == Traversability.Impassable && !wall.def.building.isWall)
                return false;

            return true;
        }
    }
}