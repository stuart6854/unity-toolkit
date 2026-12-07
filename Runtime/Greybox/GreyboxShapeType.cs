using System;
using UnityEngine;

namespace StuMillman.Toolkit.Greybox
{
    /// <summary>
    /// Shapes a <see cref="GreyboxShape"/> can generate. Sizes are in metres.
    /// Unless noted, the pivot is at the bottom centre and the shape faces +Z.
    /// </summary>
    public enum GreyboxShapeType
    {
        // Basics
        /// <summary>size = width, height, depth.</summary>
        Box = 0,
        /// <summary>Wedge rising towards +Z. size = width, height, length.</summary>
        Ramp = 1,
        /// <summary>size = diameter X, height, diameter Z. Uses segments.</summary>
        Cylinder = 2,
        /// <summary>size = base diameter X, height, base diameter Z. Uses segments.</summary>
        Cone = 3,
        /// <summary>size = diameter X, Y, Z. Uses segments.</summary>
        Sphere = 4,
        /// <summary>size = diameter X, height, diameter Z. Uses segments.</summary>
        Capsule = 5,
        /// <summary>size = outer diameter X, tube height, outer diameter Z. thickness = tube width. Uses segments.</summary>
        Torus = 6,

        // Traversal
        /// <summary>Solid straight stairs rising towards +Z. size = width, total height, total length. Uses steps.</summary>
        Stairs = 10,
        /// <summary>Pivot at the centre of the spiral. size.x = outer diameter, size.y = total height. Uses steps, innerRadius, angle.</summary>
        SpiralStairs = 11,
        /// <summary>Pivot at the centre of the curve. size.x = outer diameter, size.y = rise. Uses innerRadius, angle.</summary>
        CurvedRamp = 12,
        /// <summary>Round-topped arch. size = outer width, height, depth. thickness = leg/band width. Uses segments.</summary>
        Arch = 13,
        /// <summary>Two posts and a lintel. size = outer width, height, depth. thickness = post/lintel width.</summary>
        DoorFrame = 14,
        /// <summary>Square column with base and cap. size = shaft width, height, shaft depth.</summary>
        Pillar = 15,

        // Architecture
        /// <summary>size = length (X), height, thickness (Z, centred). Uses openings for doors and windows.</summary>
        Wall = 20,
        /// <summary>Pivot at the top surface. size = width, thickness (downwards), depth.</summary>
        Floor = 21,
        /// <summary>Floor plus four walls, optional ceiling. Pivot on the floor's top surface. size = outer width, wall height, outer depth. Uses thickness, capped, openings (on the -Z wall).</summary>
        Room = 22,
        /// <summary>L-shaped wall. Pivot at the outer corner, walls run along +X and +Z. size = X length, height, Z length. Uses thickness.</summary>
        CornerWall = 23,
        /// <summary>T-shaped wall. Main wall along X (centred), stem along +Z. size = main length, height, total depth. Uses thickness.</summary>
        TWall = 24,

        // Reference
        /// <summary>Human-scale capsule with a visor showing forward (+Z). size = width, height (default 1.8), depth.</summary>
        ReferenceFigure = 30,
        /// <summary>Row of blocks of increasing height for testing jumps and reach. size = total length, tallest height, depth. Uses steps.</summary>
        JumpGauge = 31,
    }

    /// <summary>A door or window cut into a <see cref="GreyboxShapeType.Wall"/> or the front wall of a <see cref="GreyboxShapeType.Room"/>.</summary>
    [Serializable]
    public struct GreyboxOpening
    {
        [Tooltip("Centre of the opening along the wall, in metres from the wall's centre.")]
        public float position;

        [Tooltip("Opening width in metres.")]
        public float width;

        [Tooltip("Opening height in metres.")]
        public float height;

        [Tooltip("Height of the bottom of the opening. 0 = door, ~1 = window.")]
        public float sill;

        public GreyboxOpening(float position, float width, float height, float sill = 0f)
        {
            this.position = position;
            this.width = width;
            this.height = height;
            this.sill = sill;
        }

        /// <summary>A 1 x 2.1 m door.</summary>
        public static GreyboxOpening Door(float position = 0f) => new(position, 1f, 2.1f);

        /// <summary>A 1.2 x 1.2 m window with a 1 m sill.</summary>
        public static GreyboxOpening Window(float position = 0f) => new(position, 1.2f, 1.2f, 1f);
    }
}
