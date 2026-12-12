using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace LEDWallLight
{
    public class Designator_LEDWallLight : Designator_Build
    {
        private IntVec3 startCell;
        private bool hasStartCell;
        private List<IntVec3> previewCells = new List<IntVec3>();
        private List<Rot4> previewRotations = new List<Rot4>();
        private Map map;

        public Designator_LEDWallLight() : base(ThingDef.Named("LEDWallLight"))
        {
            this.defaultLabel = "LEDStripWallLight".Translate();
            this.defaultDesc = "LEDStripWallLightDesc".Translate();
            this.icon = ContentFinder<Texture2D>.Get("UI/Designators/LEDWallLight", true);
            this.useMouseIcon = true;
            this.soundDragSustain = SoundDefOf.Designate_DragStandard;
            this.soundDragChanged = SoundDefOf.Designate_DragStandard_Changed;
            this.hotKey = KeyBindingDefOf.Misc11;
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 c)
        {
            if (!c.InBounds(map))
                return false;

            AcceptanceReport report = BasePlacementValid(c, GetBestRotation(c), map, null);
            return report;
        }

        public override void DesignateSingleCell(IntVec3 c)
        {
            if (!hasStartCell)
            {
                startCell = c;
                hasStartCell = true;
                previewCells.Clear();
                previewRotations.Clear();
                previewCells.Add(c);
                previewRotations.Add(GetBestRotation(c));
                UpdatePreview();
            }
            else
            {
                GeneratePath(startCell, c);
            }
        }

        public override void SelectedUpdate()
        {
            base.SelectedUpdate();
            map = Find.CurrentMap;

            if (hasStartCell && Event.current.type == EventType.MouseUp && Event.current.button == 0)
            {
                if (previewCells.Count > 0)
                {
                    CommitPlacement();
                }
                hasStartCell = false;
                startCell = IntVec3.Invalid;
                previewCells.Clear();
                previewRotations.Clear();
            }
        }

        public override void RenderHighlight(List<IntVec3> dragCells)
        {
            if (hasStartCell)
            {
                IntVec3 currentCell = UI.MouseCell();
                if (currentCell.InBounds(map))
                {
                    GeneratePath(startCell, currentCell);
                    DrawPreview();
                }
            }
        }

        private void GeneratePath(IntVec3 from, IntVec3 to)
        {
            previewCells.Clear();
            previewRotations.Clear();

            IntVec3 current = from;
            IntVec3 previous = IntVec3.Invalid;
            int maxSegments = 100;
            int segments = 0;

            while (current != to && segments < maxSegments)
            {
                previewCells.Add(current);
                Rot4 rot = GetBestRotation(current);
                previewRotations.Add(rot);

                IntVec3 next = GetNextCellTowards(current, to, rot, previous);
                if (next == current)
                    break;

                previous = current;
                current = next;
                segments++;
            }

            if (current == to)
            {
                previewCells.Add(current);
                previewRotations.Add(GetBestRotation(current));
            }

            UpdatePreview();
        }

        private IntVec3 GetNextCellTowards(IntVec3 current, IntVec3 target, Rot4 currentRot, IntVec3 previous)
        {
            int dx = Math.Sign(target.x - current.x);
            int dz = Math.Sign(target.z - current.z);

            List<IntVec3> candidates = new List<IntVec3>();

            if (dx != 0)
                candidates.Add(new IntVec3(current.x + dx, current.y, current.z));
            if (dz != 0)
                candidates.Add(new IntVec3(current.x, current.y, current.z + dz));

            if (candidates.Count == 0)
                return current;

            IntVec3 best = current;
            float bestDist = float.MaxValue;

            foreach (IntVec3 candidate in candidates)
            {
                if (candidate == previous)
                    continue;

                if (!candidate.InBounds(map))
                    continue;

                Rot4 rot = GetBestRotation(candidate);
                if (!BasePlacementValid(candidate, rot, map, null).Accepted)
                    continue;

                float dist = (candidate - target).LengthHorizontalSquared;
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = candidate;
                }
            }

            return best;
        }

        private Rot4 GetBestRotation(IntVec3 cell)
        {
            for (int i = 0; i < 4; i++)
            {
                Rot4 rot = new Rot4(i);
                IntVec3 wallCell = cell + rot.FacingCell;
                if (wallCell.InBounds(map))
                {
                    Building wall = wallCell.GetEdifice(map);
                    if (wall != null && (wall.def.building.isWall || wall.def.building.supportsWallAttachments))
                    {
                        return rot;
                    }
                }
            }
            return Rot4.North;
        }

        private AcceptanceReport BasePlacementValid(IntVec3 loc, Rot4 rot, Map map, Thing thingToIgnore)
        {
            if (!loc.InBounds(map))
                return false;

            IntVec3 wallCell = loc + rot.FacingCell;
            if (!wallCell.InBounds(map))
                return false;

            Building wall = wallCell.GetEdifice(map);
            if (wall == null)
                return "MustPlaceOnWall".Translate();

            if (!wall.def.building.isWall && !wall.def.building.supportsWallAttachments)
                return "MustPlaceOnWall".Translate();

            if (wall.def.passability == Traversability.Impassable && !wall.def.building.isWall)
                return "MustPlaceOnWall".Translate();

            Building_LEDWallLight existing = loc.GetFirstThing<Building_LEDWallLight>(map);
            if (existing != null && existing != thingToIgnore)
                return "SpaceAlreadyOccupied".Translate();

            return true;
        }

        private void UpdatePreview()
        {
        }

        private void DrawPreview()
        {
            // Use base designator rendering for preview
            foreach (IntVec3 cell in previewCells)
            {
                // Will be rendered by base class
            }
        }

        private void CommitPlacement()
        {
            foreach (IntVec3 cell in previewCells)
            {
                int index = previewCells.IndexOf(cell);
                if (index < previewRotations.Count)
                {
                    Rot4 rot = previewRotations[index];
                    AcceptanceReport report = BasePlacementValid(cell, rot, map, null);
                    if (report.Accepted)
                    {
                        GenConstruct.PlaceBlueprintForBuild(ThingDef.Named("LEDWallLight"), cell, map, rot, Faction.OfPlayer, null);
                    }
                }
            }
        }
    }
}