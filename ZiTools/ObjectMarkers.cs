using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Object = UnityEngine.Object;

namespace ZiTools;

public sealed class ObjectMarkers : IDisposable
{
    // Four vertices per cell, kept within 16-bit mesh indices like CellBoolDrawer
    private const int MaxCellsPerMesh = 16383;
    private const float RefreshInterval = 1f;

    private readonly Map map;
    private readonly bool followsPawns;
    private readonly List<LocalTargetInfo> targets = [];
    private readonly List<Mesh> meshes = [];
    private bool[] markedCells;
    private bool[] foundCells;
    private float nextRefreshTime;

    public ObjectMarkers(Map map, ObjectKey key)
    {
        this.map = map;
        Key = key;
        followsPawns = key.Def is ThingDef { category: ThingCategory.Pawn };
        markedCells = new bool[map.cellIndices.NumGridCells];
        foundCells = new bool[map.cellIndices.NumGridCells];
        Refresh();
    }

    public ObjectKey Key { get; }

    public void JumpToNearest()
    {
        if (targets.Count == 0)
            return;

        var cameraCell = Find.CameraDriver.MapPosition;
        Find.CameraDriver.JumpToCurrentMapLoc(targets.MinBy(target => target.Cell.DistanceToSquared(cameraCell)).Cell);
    }

    public void Draw()
    {
        if (Time.realtimeSinceStartup >= nextRefreshTime)
            Refresh();

        foreach (var mesh in meshes)
            Graphics.DrawMesh(mesh, Vector3.zero, Quaternion.identity, Textures.MarkMaterial, layer: 0);

        if (followsPawns)
            DrawPawnMarks();

        var settings = ZiToolsMod.Settings;
        if (settings.showArrowsToSelectedObject && targets.Count <= settings.maxArrowsInScreen)
            DrawArrows(settings.arrowsOffscreenOnly);
    }

    public void Dispose()
    {
        foreach (var mesh in meshes)
            Object.Destroy(mesh);
        meshes.Clear();
    }

    private void Refresh()
    {
        nextRefreshTime = Time.realtimeSinceStartup + RefreshInterval;
        MapObjects.Locate(map, Key, targets);
        if (followsPawns)
            return;

        Array.Clear(foundCells);
        foreach (var target in targets)
            AddCells(target);

        if (foundCells.AsSpan().SequenceEqual(markedCells))
            return;

        (markedCells, foundCells) = (foundCells, markedCells);
        RebuildMeshes();
    }

    private void AddCells(LocalTargetInfo target)
    {
        if (!target.HasThing)
        {
            foundCells[map.cellIndices.CellToIndex(target.Cell)] = true;
            return;
        }

        foreach (var cell in target.Thing.OccupiedRect())
        {
            if (cell.InBounds(map) && !cell.Fogged(map))
                foundCells[map.cellIndices.CellToIndex(cell)] = true;
        }
    }

    private void RebuildMeshes()
    {
        Dispose();

        var altitude = AltitudeLayer.MetaOverlays.AltitudeFor();
        var cellsLeft = markedCells.AsSpan().Count(true);
        var capacity = Math.Min(cellsLeft, MaxCellsPerMesh);
        var vertices = new List<Vector3>(capacity * 4);
        var uvs = new List<Vector2>(capacity * 4);
        var triangles = new List<int>(capacity * 6);

        for (var index = 0; index < markedCells.Length; index++)
        {
            if (!markedCells[index])
                continue;

            AddQuad(map.cellIndices.IndexToCell(index));
            cellsLeft--;
            if (cellsLeft == 0 || vertices.Count == vertices.Capacity)
                FinishMesh();
        }

        void AddQuad(IntVec3 cell)
        {
            var first = vertices.Count;
            AddCorner(0, 0);
            AddCorner(0, 1);
            AddCorner(1, 1);
            AddCorner(1, 0);
            AddTriangle(first, first + 1, first + 2);
            AddTriangle(first, first + 2, first + 3);

            void AddCorner(int x, int z)
            {
                vertices.Add(new Vector3(cell.x + x, altitude, cell.z + z));
                uvs.Add(new Vector2(x, z));
            }
        }

        void AddTriangle(int first, int second, int third)
        {
            triangles.Add(first);
            triangles.Add(second);
            triangles.Add(third);
        }

        void FinishMesh()
        {
            var mesh = new Mesh { name = nameof(ObjectMarkers) };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            meshes.Add(mesh);

            vertices.Clear();
            uvs.Clear();
            triangles.Clear();
        }
    }

    private void DrawPawnMarks()
    {
        foreach (var target in targets)
        {
            if (!target.Thing.Spawned)
                continue;

            var position = target.Thing.DrawPos.WithY(AltitudeLayer.MetaOverlays.AltitudeFor());
            Graphics.DrawMesh(MeshPool.plane10, position, Quaternion.identity, Textures.MarkMaterial, layer: 0);
        }
    }

    private void DrawArrows(bool offscreenOnly)
    {
        foreach (var target in targets)
        {
            if (!target.ThingDestroyed)
                GenDraw.DrawArrowPointingAt(target.CenterVector3, offscreenOnly);
        }
    }
}
