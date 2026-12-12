using Godot;
using GdUnit4;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class MeadowSpec
{
    [TestCase]
    public void VillagePathsMatchTextMapAndNativeTerrainConnections()
    {
        var yard = ResourceLoader.Load<PackedScene>(SpecScenes.VillageYard).Instantiate();
        var painted = new TileMapLayer();
        try
        {
            var meadow = yard.GetNode<TileMapLayer>("Meadow");
            AssertBool(meadow.CollisionEnabled).IsFalse();
            AssertThat(meadow.TileSet.TileSize).IsEqual(new Vector2I(16, 16));

            var cells = new Godot.Collections.Array<Vector2I>();
            string[] rows = File.ReadAllLines(ProjectSettings.GlobalizePath("res://tools/maps/village_yard.txt"));
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
            {
                if (rows[y][x] == '#')
                    cells.Add(new Vector2I(x, y));
            }

            AssertInt(meadow.GetUsedCells().Count).IsEqual(cells.Count);
            painted.TileSet = meadow.TileSet;
            painted.SetCellsTerrainConnect(cells, 0, 0, ignoreEmptyTerrains: false);
            foreach (Vector2I cell in cells)
            {
                TileData baked = meadow.GetCellTileData(cell);
                AssertObject(baked).IsNotNull();
                AssertInt(baked.Terrain).IsEqual(0);
                TileData native = painted.GetCellTileData(cell);
                foreach (var peer in Enum.GetValues<TileSet.CellNeighbor>())
                {
                    if (native.IsValidTerrainPeeringBit(peer))
                        AssertInt(baked.GetTerrainPeeringBit(peer)).IsEqual(native.GetTerrainPeeringBit(peer));
                }
            }
        }
        finally
        {
            painted.Free();
            yard.Free();
        }
    }
}
