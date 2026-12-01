#nullable enable
using System;
using System.Collections.Generic;
using System.IO;

namespace VoxelMining;

public static class TestSuite
{
    public static int Run(TextWriter output)
    {
        int pass = 0;
        int fail = 0;
        void Check(bool ok, string name, string detail)
        {
            if (ok)
            {
                pass++;
                output.WriteLine("PASS " + name);
            }
            else
            {
                fail++;
                output.WriteLine("FAIL " + name + " — " + detail);
            }
        }

        VoxelSetGet(Check);
        Meshing(Check);
        Boxes(Check);
        Mining(Check);
        Generation(Check);
        ConnectivityChecks(Check);
        DebrisChecks(Check);
        UpgradeChecks(Check);
        SaveChecks(Check);
        Round2Checks(Check);

        output.WriteLine("Results: " + pass + " passed, " + fail + " failed");
        return fail;
    }

    static void VoxelSetGet(Action<bool, string, string> check)
    {
        var grid = new VoxelGrid(4, 4, 4);
        check(grid.Get(1, 2, 3) == VoxelId.Air, "voxel_default_air", "expected air");
        check(grid.Set(1, 2, 3, VoxelId.Iron), "voxel_set_in_bounds", "set returned false");
        check(grid.Get(1, 2, 3) == VoxelId.Iron, "voxel_get_roundtrip", "got " + grid.Get(1, 2, 3));
        check(grid.SolidCount == 1, "voxel_solid_count", "count " + grid.SolidCount);
        grid.Set(1, 2, 3, VoxelId.Air);
        check(grid.SolidCount == 0 && grid.Get(1, 2, 3) == VoxelId.Air, "voxel_clear_count", "count " + grid.SolidCount);
        check(!grid.Set(-1, 0, 0, VoxelId.Rock), "voxel_reject_oob", "oob set succeeded");
        check(grid.Get(-1, 0, 0) == VoxelId.Air, "voxel_oob_reads_air", "oob was not air");
        check(ChunkMath.Index(0) == 0 && ChunkMath.Index(15) == 0 && ChunkMath.Index(16) == 1 && ChunkMath.Index(31) == 1,
            "chunk_index_edges", "chunk edges did not map");
        check(ChunkMath.Count(32) == 2 && ChunkMath.Count(16) == 1, "chunk_count", "unexpected chunk count");
    }

    static void Meshing(Action<bool, string, string> check)
    {
        var one = new VoxelGrid(1, 1, 1);
        one.Set(0, 0, 0, VoxelId.Rock);
        MeshData single = GreedyMesher.Build(one);
        check(single.QuadCount == 6, "mesh_single_voxel_six_faces", "quads " + single.QuadCount);
        check(single.Indices.Count / 3 == 12, "mesh_single_voxel_triangles", "triangles " + (single.Indices.Count / 3));
        check(NormalsPointOut(single, 0.5f, 0.5f, 0.5f), "mesh_normals_point_out", "a normal faced inward");

        var row = new VoxelGrid(4, 1, 1);
        for (int x = 0; x < 4; x++)
            row.Set(x, 0, 0, VoxelId.Rock);
        MeshData merged = GreedyMesher.Build(row);
        check(merged.QuadCount == 6, "mesh_greedy_merges_row", "quads " + merged.QuadCount + " (naive would be 24, culled 16)");

        var pair = new VoxelGrid(2, 1, 1);
        pair.Set(0, 0, 0, VoxelId.Rock);
        pair.Set(1, 0, 0, VoxelId.Gold);
        MeshData ores = GreedyMesher.Build(pair);
        check(ores.QuadCount == 10, "mesh_different_materials_do_not_merge", "quads " + ores.QuadCount);

        var rod = new VoxelGrid(32, 1, 1);
        for (int x = 0; x < 32; x++)
            rod.Set(x, 0, 0, VoxelId.Rock);
        MeshData left = GreedyMesher.Build(rod, 0, 0, 0, 16, 1, 1);
        MeshData right = GreedyMesher.Build(rod, 16, 0, 0, 16, 1, 1);
        MeshData whole = GreedyMesher.Build(rod);
        check(whole.QuadCount == 6, "mesh_full_rod_six_faces", "quads " + whole.QuadCount);
        check(left.QuadCount == 5 && right.QuadCount == 5, "mesh_chunk_boundary_culled",
            "left " + left.QuadCount + " right " + right.QuadCount);

        var cube = new VoxelGrid(2, 2, 2);
        for (int z = 0; z < 2; z++)
            for (int y = 0; y < 2; y++)
                for (int x = 0; x < 2; x++)
                    cube.Set(x, y, z, VoxelId.Copper);
        check(GreedyMesher.Build(cube).QuadCount == 6, "mesh_solid_cube_outer_faces", "cube was not one quad per side");
    }

    static bool NormalsPointOut(MeshData mesh, float cx, float cy, float cz)
    {
        for (int t = 0; t < mesh.Indices.Count; t += 3)
        {
            int i0 = mesh.Indices[t];
            int i1 = mesh.Indices[t + 1];
            int i2 = mesh.Indices[t + 2];
            float ax = mesh.Positions[i0 * 3] - cx;
            float ay = mesh.Positions[i0 * 3 + 1] - cy;
            float az = mesh.Positions[i0 * 3 + 2] - cz;
            float nx = mesh.Normals[i0 * 3];
            float ny = mesh.Normals[i0 * 3 + 1];
            float nz = mesh.Normals[i0 * 3 + 2];
            if (ax * nx + ay * ny + az * nz <= 0.01f)
                return false;
            float ex = mesh.Positions[i1 * 3] - mesh.Positions[i0 * 3];
            float ey = mesh.Positions[i1 * 3 + 1] - mesh.Positions[i0 * 3 + 1];
            float ez = mesh.Positions[i1 * 3 + 2] - mesh.Positions[i0 * 3 + 2];
            float fx = mesh.Positions[i2 * 3] - mesh.Positions[i0 * 3];
            float fy = mesh.Positions[i2 * 3 + 1] - mesh.Positions[i0 * 3 + 1];
            float fz = mesh.Positions[i2 * 3 + 2] - mesh.Positions[i0 * 3 + 2];
            float gx = ey * fz - ez * fy;
            float gy = ez * fx - ex * fz;
            float gz = ex * fy - ey * fx;
            if (gx * nx + gy * ny + gz * nz <= 0f)
                return false;
        }
        return mesh.QuadCount > 0;
    }

    static void Boxes(Action<bool, string, string> check)
    {
        var one = new VoxelGrid(1, 1, 1);
        one.Set(0, 0, 0, VoxelId.Rock);
        List<VoxelBox> single = BoxBuilder.Build(one);
        check(single.Count == 1 && single[0].SizeX == 1, "boxes_single_voxel", "count " + single.Count);

        var cube = new VoxelGrid(3, 2, 2);
        for (int z = 0; z < 2; z++)
            for (int y = 0; y < 2; y++)
                for (int x = 0; x < 3; x++)
                    cube.Set(x, y, z, VoxelId.Rock);
        List<VoxelBox> merged = BoxBuilder.Build(cube);
        check(merged.Count == 1 && merged[0].SizeX == 3 && merged[0].SizeY == 2 && merged[0].SizeZ == 2,
            "boxes_solid_block_is_one", "count " + merged.Count);

        var ell = new VoxelGrid(2, 2, 1);
        ell.Set(0, 0, 0, VoxelId.Rock);
        ell.Set(1, 0, 0, VoxelId.Rock);
        ell.Set(0, 1, 0, VoxelId.Rock);
        check(BoxBuilder.Build(ell).Count == 2, "boxes_ell_is_two", "L should be two boxes");
    }

    static void Mining(Action<bool, string, string> check)
    {
        var grid = new VoxelGrid(3, 3, 3);
        grid.Set(1, 1, 1, VoxelId.Rock);
        var inv = new Inventory(Tuning.InventoryCapacity);
        var tool = ToolStats.Starter();
        var session = new MineSession();
        var cell = new Int3(1, 1, 1);
        MineTick partial = session.Tick(grid, cell, tool, inv, 0.1f);
        check(!partial.Broke && partial.Progress > 0f && partial.Progress < 1f && grid.Get(cell) == VoxelId.Rock,
            "mine_progress_is_partial", "progress " + partial.Progress);

        bool broke = false;
        VoxelId mined = VoxelId.Air;
        for (int i = 0; i < 30; i++)
        {
            MineTick tick = session.Tick(grid, cell, tool, inv, 0.1f);
            if (!tick.Broke)
                continue;
            broke = true;
            mined = tick.Mined;
        }
        check(broke && mined == VoxelId.Rock, "mine_breaks_rock", "broke " + broke + " mined " + mined);
        check(grid.Get(cell) == VoxelId.Air, "mine_removes_voxel", "cell " + grid.Get(cell));
        check(inv.Count(VoxelId.Rock) == 1 && inv.Total == 1, "mine_adds_inventory", "rock " + inv.Count(VoxelId.Rock));

        grid.Set(0, 0, 0, VoxelId.Crystal);
        var hard = new MineSession();
        MineTick denied = MineTick.Idle;
        for (int i = 0; i < 40; i++)
            denied = hard.Tick(grid, new Int3(0, 0, 0), tool, inv, 0.2f);
        check(denied.TooHard && grid.Get(0, 0, 0) == VoxelId.Crystal && inv.Count(VoxelId.Crystal) == 0,
            "mine_respects_hardness", "tooHard " + denied.TooHard + " cell " + grid.Get(0, 0, 0));

        var fullGrid = new VoxelGrid(2, 1, 1);
        fullGrid.Set(0, 0, 0, VoxelId.Copper);
        var full = new Inventory(1);
        full.TryAdd(VoxelId.Rock, 1);
        var blocked = new MineSession();
        MineTick stuck = MineTick.Idle;
        for (int i = 0; i < 20; i++)
            stuck = blocked.Tick(fullGrid, new Int3(0, 0, 0), tool, full, 0.2f);
        check(stuck.InventoryFull && fullGrid.Get(0, 0, 0) == VoxelId.Copper && full.Count(VoxelId.Copper) == 0,
            "mine_blocked_when_inventory_full", "full " + stuck.InventoryFull);
    }

    static void Generation(Action<bool, string, string> check)
    {
        var a = new VoxelGrid(Tuning.WorldSize, Tuning.WorldSize, Tuning.WorldSize);
        var b = new VoxelGrid(Tuning.WorldSize, Tuning.WorldSize, Tuning.WorldSize);
        var aa = new HashSet<Int3>();
        var bb = new HashSet<Int3>();
        AsteroidGen.Fill(a, Tuning.GenSeed, aa);
        AsteroidGen.Fill(b, Tuning.GenSeed, bb);
        check(a.Checksum() == b.Checksum() && a.SolidCount == b.SolidCount, "asteroid_gen_deterministic",
            a.Checksum() + " vs " + b.Checksum());
        check(a.SolidCount > 2000 && a.SolidCount < 20000, "asteroid_gen_solid_count", "solids " + a.SolidCount);
        check(aa.Count > 10, "asteroid_gen_has_core_anchors", "anchors " + aa.Count);

        int kinds = 0;
        for (int id = 1; id <= 5; id++)
        {
            if (CountId(a, (VoxelId)id) > 0)
                kinds++;
        }
        check(kinds >= 4, "asteroid_gen_mixed_materials", "kinds " + kinds);
        MeshData mesh = GreedyMesher.Build(a);
        check(mesh.QuadCount > 100 && mesh.QuadCount < a.SolidCount * 6, "mesh_asteroid_produces_faces",
            "quads " + mesh.QuadCount + " solids " + a.SolidCount);
    }

    static void ConnectivityChecks(Action<bool, string, string> check)
    {
        var bar = new VoxelGrid(5, 1, 1);
        for (int x = 0; x < 5; x++)
            bar.Set(x, 0, 0, VoxelId.Rock);
        var anchors = new HashSet<Int3> { new(0, 0, 0) };
        bar.Set(2, 0, 0, VoxelId.Air);
        List<List<Int3>> islands = Connectivity.FindDetached(bar, new Int3(2, 0, 0), anchors);
        bool islandOk = islands.Count == 1 && Has(islands[0], 3, 0, 0) && Has(islands[0], 4, 0, 0) && !Has(islands[0], 1, 0, 0);
        check(islandOk, "connectivity_cut_detects_island", "islands " + islands.Count);

        var loop = new VoxelGrid(3, 3, 1);
        for (int y = 0; y < 3; y++)
        {
            for (int x = 0; x < 3; x++)
            {
                if (x == 1 && y == 1)
                    continue;
                loop.Set(x, y, 0, VoxelId.Rock);
            }
        }
        var loopAnchors = new HashSet<Int3> { new(0, 0, 0) };
        loop.Set(1, 0, 0, VoxelId.Air);
        List<List<Int3>> still = Connectivity.FindDetached(loop, new Int3(1, 0, 0), loopAnchors);
        check(still.Count == 0, "connectivity_loop_stays_anchored", "detached " + still.Count);

        var plus = new VoxelGrid(3, 3, 1);
        plus.Set(1, 0, 0, VoxelId.Rock);
        plus.Set(0, 1, 0, VoxelId.Rock);
        plus.Set(1, 1, 0, VoxelId.Rock);
        plus.Set(2, 1, 0, VoxelId.Rock);
        plus.Set(1, 2, 0, VoxelId.Rock);
        var plusAnchors = new HashSet<Int3> { new(1, 0, 0) };
        plus.Set(1, 1, 0, VoxelId.Air);
        List<List<Int3>> many = Connectivity.FindDetached(plus, new Int3(1, 1, 0), plusAnchors);
        check(many.Count == 3, "connectivity_split_yields_multiple_islands", "islands " + many.Count);

        var two = new VoxelGrid(3, 1, 1);
        two.Set(0, 0, 0, VoxelId.Iron);
        two.Set(2, 0, 0, VoxelId.Gold);
        check(Connectivity.AllComponents(two).Count == 2, "connectivity_all_components", "expected two separate components");
    }

    static bool Has(List<Int3> cells, int x, int y, int z)
    {
        for (int i = 0; i < cells.Count; i++)
        {
            if (cells[i].X == x && cells[i].Y == y && cells[i].Z == z)
                return true;
        }
        return false;
    }

    static void DebrisChecks(Action<bool, string, string> check)
    {
        check(DebrisPolicy.IsGravel(1) && DebrisPolicy.IsGravel(Tuning.GravelBelow - 1) && !DebrisPolicy.IsGravel(Tuning.GravelBelow),
            "debris_gravel_threshold", "gravel cutoff mismatch");

        var under = new List<DebrisLive>();
        for (int i = 0; i < Tuning.MaxDebris - 1; i++)
            under.Add(new DebrisLive(i, 8, false, i));
        check(DebrisPolicy.ChooseDespawn(under) == -1, "debris_policy_under_cap_keeps_all", "despawned while under the cap");

        var full = new List<DebrisLive>();
        for (int i = 0; i < Tuning.MaxDebris; i++)
            full.Add(new DebrisLive(i, 12, false, i));
        full[4] = new DebrisLive(4, 12, true, 2f);
        full[9] = new DebrisLive(9, 4, true, 30f);
        check(DebrisPolicy.ChooseDespawn(full) == 9, "debris_policy_despawns_oldest_sleeper_at_cap",
            "chose " + DebrisPolicy.ChooseDespawn(full));
    }

    static void UpgradeChecks(Action<bool, string, string> check)
    {
        var inv = new Inventory(40);
        inv.TryAdd(VoxelId.Rock, 10);
        var tool = ToolStats.Starter();
        float before = tool.MineRate;
        int cost = UpgradeShop.Cost(UpgradeId.Speed, 1)[0].n;
        bool bought = UpgradeShop.TryBuy(UpgradeId.Speed, inv, tool);
        check(bought && tool.MineRate > before && tool.SpeedLevel == 1 && inv.Count(VoxelId.Rock) == 10 - cost,
            "upgrade_speed_consumes_and_raises_rate",
            "rate " + tool.MineRate + " rock " + inv.Count(VoxelId.Rock));

        var poor = new Inventory(40);
        poor.TryAdd(VoxelId.Rock, 1);
        var poorTool = ToolStats.Starter();
        float poorRate = poorTool.MineRate;
        check(!UpgradeShop.TryBuy(UpgradeId.Speed, poor, poorTool) && poorTool.MineRate == poorRate && poor.Count(VoxelId.Rock) == 1,
            "upgrade_rejects_when_poor", "rock " + poor.Count(VoxelId.Rock));

        var hard = new Inventory(40);
        hard.TryAdd(VoxelId.Copper, 6);
        var hardTool = ToolStats.Starter();
        bool tier = UpgradeShop.TryBuy(UpgradeId.Hardness, hard, hardTool);
        check(tier && hardTool.HardnessTier == Tuning.StartHardness + 1 && hard.Count(VoxelId.Copper) == 0,
            "upgrade_hardness_unlocks_tier", "tier " + hardTool.HardnessTier);

        var pack = new Inventory(Tuning.InventoryCapacity);
        pack.TryAdd(VoxelId.Rock, 8);
        var packTool = ToolStats.Starter();
        int capBefore = pack.Capacity;
        bool bigger = UpgradeShop.TryBuy(UpgradeId.Capacity, pack, packTool);
        check(bigger && pack.Capacity == capBefore + 12 && pack.Count(VoxelId.Rock) == 0,
            "upgrade_capacity_raises_limit", "capacity " + pack.Capacity);

        var rich = new Inventory(400);
        rich.TryAdd(VoxelId.Rock, 400);
        var maxed = ToolStats.Starter();
        int buys = 0;
        for (int i = 0; i < 8; i++)
        {
            if (UpgradeShop.TryBuy(UpgradeId.Speed, rich, maxed))
                buys++;
        }
        check(buys == UpgradeShop.MaxLevel(UpgradeId.Speed) && !UpgradeShop.TryBuy(UpgradeId.Speed, rich, maxed),
            "upgrade_rejects_at_max_level", "buys " + buys);
    }

    static void SaveChecks(Action<bool, string, string> check)
    {
        var inv = new Inventory(50);
        inv.TryAdd(VoxelId.Iron, 4);
        inv.TryAdd(VoxelId.Gold, 1);
        var tool = ToolStats.Starter();
        tool.MineRate = 3.25f;
        tool.HardnessTier = 3;
        tool.SpeedLevel = 1;
        var cleared = new List<Int3> { new(4, 5, 6), new(1, 1, 1) };
        string text = SaveGame.Write(inv, tool, cleared);
        bool ok = SaveGame.TryRead(text, out Inventory loaded, out ToolStats loadedTool, out List<Int3> loadedCleared);
        check(ok && loaded.Count(VoxelId.Iron) == 4 && loaded.Count(VoxelId.Gold) == 1 && loaded.Capacity == 50,
            "save_roundtrip_inventory", "iron " + loaded.Count(VoxelId.Iron));
        check(ok && loadedTool.MineRate == 3.25f && loadedTool.HardnessTier == 3 && loadedTool.SpeedLevel == 1,
            "save_roundtrip_tool", "rate " + loadedTool.MineRate);
        check(ok && loadedCleared.Count == 2 && loadedCleared[0] == new Int3(4, 5, 6),
            "save_roundtrip_cleared_voxels", "count " + loadedCleared.Count);
        check(!SaveGame.TryRead("nope", out _, out _, out _), "save_rejects_bad_header", "accepted junk");
        string v1 = "v1\n2.4 4.5 2 0 0 0 36\n1 0 0 0 0\n3 4 5\n";
        check(SaveGame.TryRead(v1, out Inventory v1Inv, out _, out List<Int3> v1Cleared, out List<SavedDebris> v1Debris)
            && v1Inv.Count(VoxelId.Rock) == 1 && v1Cleared.Count == 1 && v1Cleared[0] == new Int3(3, 4, 5) && v1Debris.Count == 0,
            "save_v1_loads_without_debris", "cleared " + v1Cleared.Count);

        var piece = new SavedDebris
        {
            Px = 1.5f,
            Py = 2.25f,
            Pz = -3f,
            Basis = SavedDebris.Identity(),
            Lx = 0.4f,
            Ly = 0.1f,
            Lz = -1.2f,
            Ax = 0f,
            Ay = 0.35f,
            Az = -0.1f,
            Sleeping = false,
            Frozen = true,
            Grid = new VoxelGrid(2, 2, 1),
        };
        piece.Grid.Set(0, 0, 0, VoxelId.Copper);
        piece.Grid.Set(1, 1, 0, VoxelId.Gold);
        string withAir = SaveGame.Write(inv, tool, cleared, new List<SavedDebris> { piece });
        bool airOk = SaveGame.TryRead(withAir, out _, out ToolStats airTool, out List<Int3> airCleared, out List<SavedDebris> air);
        SavedDebris back = airOk && air.Count == 1 ? air[0] : new SavedDebris();
        check(airOk && air.Count == 1 && back.Frozen && !back.Sleeping
            && back.Px == 1.5f && back.Lz == -1.2f && back.Ay == 0.35f
            && back.Grid.Get(0, 0, 0) == VoxelId.Copper && back.Grid.Get(1, 1, 0) == VoxelId.Gold
            && back.Grid.Get(1, 0, 0) == VoxelId.Air
            && airCleared.Count == 2 && airTool.HardnessTier == 3,
            "save_roundtrip_airborne_debris",
            "count " + air.Count + " copper " + back.Grid.Get(0, 0, 0));
    }

    static void Round2Checks(Action<bool, string, string> check)
    {
        var pack = new Inventory(40);
        pack.TryAdd(VoxelId.Rock, 4);
        pack.TryAdd(VoxelId.Copper, 2);
        int credits = Market.DepositAll(pack);
        check(credits == 4 * 1 + 2 * 3 && pack.Count(VoxelId.Rock) == 0 && pack.Count(VoxelId.Copper) == 0 && pack.Total == 0,
            "deposit_converts_ore_to_credits", "credits " + credits + " left " + pack.Total);
        check(Market.DepositAll(pack) == 0, "deposit_empty_pack_is_zero", "got credits from nothing");

        check(PadMap.Mine(0.8f) && !PadMap.Mine(0.2f), "pad_rt_mines", "trigger threshold");
        check(PadMap.ActionForButton(PadMap.ButtonA) == PadAction.Jump, "pad_a_jumps", "A");
        check(PadMap.ActionForButton(PadMap.ButtonY) == PadAction.Pack, "pad_y_opens_pack", "Y");
        check(PadMap.ActionForButton(PadMap.ButtonX) == PadAction.Upgrades, "pad_x_opens_upgrades", "X");
        check(PadMap.ActionForButton(PadMap.ButtonStart) == PadAction.Pause, "pad_start_pauses", "Start");
        check(PadMap.Buy(PadMap.ActionForButton(PadMap.ButtonDpadUp)) == UpgradeId.Speed
            && PadMap.Buy(PadMap.ActionForButton(PadMap.ButtonDpadRight)) == UpgradeId.Range
            && PadMap.Buy(PadMap.ActionForButton(PadMap.ButtonDpadDown)) == UpgradeId.Hardness
            && PadMap.Buy(PadMap.ActionForButton(PadMap.ButtonDpadLeft)) == UpgradeId.Capacity,
            "pad_dpad_buys_four_upgrades", "dpad map");
        float yaw = PadMap.LookYaw(1f, 0.5f);
        check(Math.Abs(yaw - (-PadMap.LookSpeed * 0.5f)) < 0.0001f && PadMap.LookYaw(0.05f, 0.5f) == 0f,
            "pad_look_uses_sensitivity", "yaw " + yaw);

        string project = FindProjectGodot();
        bool found = project.Length > 0 && File.Exists(project);
        string text = found ? File.ReadAllText(project) : "";
        check(found && BlockHas(text, "mine=", "\"axis\":5"), "project_rt_bound_to_mine", found ? "mine action" : "no project.godot");
        check(found && BlockHas(text, "inventory=", "\"button_index\":3"), "project_y_bound_to_pack", "inventory");
        check(found && BlockHas(text, "upgrade=", "\"button_index\":2"), "project_x_bound_to_upgrades", "upgrade");
        check(found && BlockHas(text, "jump=", "\"button_index\":0"), "project_a_bound_to_jump", "jump");
        check(found && BlockHas(text, "pause=", "\"button_index\":6"), "project_start_bound_to_pause", "pause");

        var tool = ToolStats.Starter();
        var inv = new Inventory(10);
        check(!Goal.TierReached(tool) && !Goal.CrystalMined(inv) && !Goal.Complete(tool, inv),
            "objective_starts_open", Goal.Line(tool, inv));
        tool.HardnessTier = Goal.IronTier;
        check(Goal.TierReached(tool) && !Goal.Complete(tool, inv), "objective_tier_step", "tier " + tool.HardnessTier);
        tool.HardnessTier = Goal.CrystalTier;
        inv.TryAdd(VoxelId.Crystal, 1);
        check(Goal.Complete(tool, inv), "objective_complete_on_crystal", Goal.Line(tool, inv));

        string summary = UpgradeShop.HardnessSummary(ToolStats.Starter());
        check(summary.Contains("upgrades 0/3") && summary.Contains("tool tier 2/5"),
            "upgrade_label_separates_rank_and_tool_tier", summary);

        check(Math.Abs(HudLayout.ScaleFor(1280, 720) - 1f) < 0.001f, "hud_scale_720p", "scale");
        check(HudLayout.ScaleFor(1280, 800) > 1f && HudLayout.ScaleFor(1280, 800) < 1.2f, "hud_scale_deck", "scale " + HudLayout.ScaleFor(1280, 800));
        check(Math.Abs(HudLayout.ScaleFor(1920, 1080) - 1.5f) < 0.001f, "hud_scale_1080p", "scale");
        check(HudLayout.CountsHeight(1f) >= (int)(HudLayout.CountRows * HudLayout.RowPx), "hud_counts_fit_six_rows", "height " + HudLayout.CountsHeight(1f));
        check(HudFits(1280, 720) && HudFits(1280, 800) && HudFits(1920, 1080),
            "hud_labels_inside_margin", HudFitDetail());

        var rich = new VoxelGrid(32, 32, 32);
        var anchors = new HashSet<Int3>();
        AsteroidGen.Fill(rich, 11, anchors, 10f, 0.9f);
        check(CountId(rich, VoxelId.Crystal) > 30, "rich_core_is_crystal", "crystal " + CountId(rich, VoxelId.Crystal));
    }

    static bool HudFits(int width, int height) => HudLayout.Fits(width, height, out _);

    static string HudFitDetail()
    {
        if (!HudLayout.Fits(1280, 720, out string a))
            return "720 " + a;
        if (!HudLayout.Fits(1280, 800, out string b))
            return "800 " + b;
        if (!HudLayout.Fits(1920, 1080, out string c))
            return "1080 " + c;
        return "";
    }

    static bool BlockHas(string text, string action, string needle)
    {
        int at = text.IndexOf(action, StringComparison.Ordinal);
        if (at < 0)
            return false;
        int end = text.IndexOf("\n}", at, StringComparison.Ordinal);
        if (end < 0)
            return false;
        return text.Substring(at, end - at).Contains(needle, StringComparison.Ordinal);
    }

    static string FindProjectGodot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            string candidate = Path.Combine(dir.FullName, "project.godot");
            if (File.Exists(candidate))
            {
                string head = File.ReadAllText(candidate);
                if (head.Contains("Voxel Mining", StringComparison.Ordinal))
                    return candidate;
            }
            dir = dir.Parent;
        }
        string walk = Directory.GetCurrentDirectory();
        var cwd = new DirectoryInfo(walk);
        while (cwd != null)
        {
            string candidate = Path.Combine(cwd.FullName, "project.godot");
            if (File.Exists(candidate) && File.ReadAllText(candidate).Contains("Voxel Mining", StringComparison.Ordinal))
                return candidate;
            cwd = cwd.Parent;
        }
        return "";
    }

    static int CountId(VoxelGrid grid, VoxelId id)
    {
        int n = 0;
        for (int z = 0; z < grid.SizeZ; z++)
            for (int y = 0; y < grid.SizeY; y++)
                for (int x = 0; x < grid.SizeX; x++)
                    if (grid.Get(x, y, z) == id)
                        n++;
        return n;
    }
}
