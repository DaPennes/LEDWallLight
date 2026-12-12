using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace LEDWallLight
{
    public class Graphic_LEDStrip : Graphic_Collection
    {
        private const float LightOffsetDistance = 0.9f;

        public override Material MatSingle
        {
            get
            {
                return subGraphics[0].MatSingle;
            }
        }

        public override Material MatSingleFor(Thing thing)
        {
            Building_LEDWallLight led = thing as Building_LEDWallLight;
            if (led != null)
            {
                return GetConnectionMat(led);
            }
            return subGraphics[0].MatSingle;
        }

        private Material GetConnectionMat(Building_LEDWallLight led)
        {
            Map map = led.Map;
            if (map == null)
                return subGraphics[0].MatSingle;

            Rot4 rot = led.Rotation;
            IntVec3 wallCell = led.Position + rot.FacingCell;

            bool hasNorth = false;
            bool hasSouth = false;
            bool hasEast = false;
            bool hasWest = false;

            IntVec3[] adjacent = new IntVec3[]
            {
                new IntVec3(led.Position.x, led.Position.y, led.Position.z - 1), // North
                new IntVec3(led.Position.x, led.Position.y, led.Position.z + 1), // South
                new IntVec3(led.Position.x - 1, led.Position.y, led.Position.z), // West
                new IntVec3(led.Position.x + 1, led.Position.y, led.Position.z), // East
            };

            for (int i = 0; i < adjacent.Length; i++)
            {
                IntVec3 adj = adjacent[i];
                List<Thing> things = map.thingGrid.ThingsListAt(adj);
                foreach (Thing t in things)
                {
                    Building_LEDWallLight ledNeighbor = t as Building_LEDWallLight;
                    if (ledNeighbor != null)
                    {
                        Rot4 neighborRot = ledNeighbor.Rotation;
                        IntVec3 neighborWallCell = ledNeighbor.Position + neighborRot.FacingCell;
                        if (neighborWallCell == wallCell)
                        {
                            if (i == 0) hasNorth = true;
                            else if (i == 1) hasSouth = true;
                            else if (i == 2) hasWest = true;
                            else if (i == 3) hasEast = true;
                        }
                    }
                }
            }

            int connections = (hasNorth ? 1 : 0) + (hasSouth ? 1 : 0) + (hasEast ? 1 : 0) + (hasWest ? 1 : 0);

            string suffix = "";
            if (connections == 0)
            {
                suffix = "_end";
            }
            else if (connections == 1)
            {
                if (hasNorth || hasSouth)
                    suffix = "_straight_v";
                else
                    suffix = "_straight_h";
            }
            else if (connections == 2)
            {
                if ((hasNorth && hasSouth) || (hasEast && hasWest))
                {
                    suffix = hasNorth ? "_straight_v" : "_straight_h";
                }
                else
                {
                    suffix = "_corner";
                }
            }
            else if (connections == 3)
            {
                suffix = "_t";
            }
            else if (connections == 4)
            {
                suffix = "_cross";
            }

            string texPath = "Things/Buildings/LEDWallLight/LEDWallLight" + suffix;
            UnityEngine.Material mat = MaterialPool.MatFrom(texPath, ShaderDatabase.Transparent, Color.white);
            return mat;
        }

        public override void DrawWorker(Vector3 loc, Rot4 rot, ThingDef thingDef, Thing thing, float extraRotation)
        {
            Building_LEDWallLight led = thing as Building_LEDWallLight;
            if (led != null)
            {
                UnityEngine.Material mat = GetConnectionMat(led);
                Vector3 drawPos = loc;
                Vector3 offset = rot.AsAngle == 0 ? new Vector3(0, 0, -LightOffsetDistance) :
                               rot.AsAngle == 90 ? new Vector3(LightOffsetDistance, 0, 0) :
                               rot.AsAngle == 180 ? new Vector3(0, 0, LightOffsetDistance) :
                               new Vector3(-LightOffsetDistance, 0, 0);
                drawPos += offset;
                Matrix4x4 matrix = default;
                matrix.SetTRS(drawPos, Quaternion.AngleAxis(rot.AsAngle, Vector3.up), Vector3.one);
                Graphics.DrawMesh(MeshPool.plane10, matrix, mat, 0);
            }
            else
            {
                base.DrawWorker(loc, rot, thingDef, thing, extraRotation);
            }
        }

        public override Graphic GetColoredVersion(Shader newShader, Color newColor, Color newColorTwo)
        {
            return new Graphic_LEDStrip
            {
                subGraphics = this.subGraphics,
                data = this.data,
                color = newColor,
                colorTwo = newColorTwo
            };
        }
    }
}