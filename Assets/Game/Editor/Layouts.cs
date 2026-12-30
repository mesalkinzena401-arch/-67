using System.Collections.Generic;

namespace P67.EditorTools
{
    public enum Edge { Open, Wall, Door, Window, Gap }

    public class RoomDef
    {
        public string id, floor = "TileFloor", low = "PaintGreen", high = "Plaster";
        public int lamp = 2;              // 0 нет, 1 горит, 2 мигает, 3 ждёт генератора
        public bool windows = true;
        public List<int[]> rects = new List<int[]>();
    }

    public class DoorDef
    {
        public int x, z; public bool west;  // west: западная грань клетки, иначе южная
        public string uid, key, line = "Заперто.", unlock;
        public bool metal, power, gap;
    }

    public class PropDef { public string name; public int x, z; public char side; public float off, inset, yaw, y; }

    public class ItemDef
    {
        public string kind, model, uid, id, title, text, line, flag;
        public int x, z; public float dx, dz, y, yaw;
        public bool document;
    }

    /// <summary>Марш на следующий этаж: клетки (x,z) и (x,z+1), подъём на север. walk: столбец прохода рядом.</summary>
    public class StairDef { public int x, z, walk; }

    /// <summary>План одного этажа из клеток 3x3 метра.</summary>
    public class FloorPlan
    {
        public int W, H;
        public List<RoomDef> rooms = new List<RoomDef>();
        public List<DoorDef> doors = new List<DoorDef>();
        public List<PropDef> props = new List<PropDef>();
        public List<ItemDef> items = new List<ItemDef>();
        public HashSet<int> holes = new HashSet<int>();      // клетки без пола (лестница)
        public HashSet<int> noCeiling = new HashSet<int>();
        public List<StairDef> stairs = new List<StairDef>();
        public bool bars = true;

        public void Stair(int x, int z, int walk)
        {
            stairs.Add(new StairDef { x = x, z = z, walk = walk });
            noCeiling.Add(x + z * 100); noCeiling.Add(x + (z + 1) * 100);
        }

        int[,] map;

        public int RoomAt(int x, int z)
        {
            if (map == null)
            {
                map = new int[W, H];
                for (int i = 0; i < W; i++) for (int j = 0; j < H; j++) map[i, j] = -1;
                for (int r = 0; r < rooms.Count; r++)
                    foreach (var q in rooms[r].rects)
                        for (int i = q[0]; i < q[0] + q[2]; i++) for (int j = q[1]; j < q[1] + q[3]; j++) map[i, j] = r;
            }
            return x < 0 || z < 0 || x >= W || z >= H ? -1 : map[x, z];
        }

        public DoorDef DoorAt(int x, int z, bool west) => doors.Find(d => d.x == x && d.z == z && d.west == west);

        public Edge EdgeAt(int x, int z, bool west)
        {
            int a = RoomAt(x, z), b = west ? RoomAt(x - 1, z) : RoomAt(x, z - 1);
            var d = DoorAt(x, z, west);
            if (d != null) return d.gap ? Edge.Gap : Edge.Door;
            if (a == b) return Edge.Open;
            if (a < 0 || b < 0)
            {
                var r = rooms[a < 0 ? b : a];
                int k = west ? z : x;
                return r.windows && k % 2 == 1 ? Edge.Window : Edge.Wall;
            }
            return Edge.Wall;
        }

        public RoomDef Room(string id, int lamp, string floor, string low, string high, params int[][] rects)
        {
            var r = new RoomDef { id = id, lamp = lamp, floor = floor, low = low, high = high };
            r.rects.AddRange(rects);
            rooms.Add(r);
            return r;
        }

        public DoorDef Door(int x, int z, bool west, string uid, bool metal = false)
        {
            var d = new DoorDef { x = x, z = z, west = west, uid = uid, metal = metal };
            doors.Add(d);
            return d;
        }

        public void Gap(int x, int z, bool west) => doors.Add(new DoorDef { x = x, z = z, west = west, gap = true });
        public void Prop(string n, int x, int z, char side, float off = 0f, float inset = 0f, float yaw = 0f, float y = 0f) =>
            props.Add(new PropDef { name = n, x = x, z = z, side = side, off = off, inset = inset, yaw = yaw, y = y });

        public ItemDef Item(string kind, string model, string uid, string id, string title, int x, int z, float dx, float dz, float y, float yaw = 0f)
        {
            var i = new ItemDef { kind = kind, model = model, uid = uid, id = id, title = title, x = x, z = z, dx = dx, dz = dz, y = y, yaw = yaw };
            items.Add(i);
            return i;
        }
    }

    public static class Layouts
    {
        static int[] R(int x, int z, int w, int h) => new[] { x, z, w, h };

        // ---------------- СЕКТОР A ----------------
        public static FloorPlan SectorA()
        {
            var f = new FloorPlan { W = 13, H = 9 };
            f.Room("hall", 1, "TileFloor", "PaintGreen", "Plaster", R(5, 0, 3, 4), R(0, 4, 13, 1));
            f.Room("ward1", 2, "Wood", "PaintGreen", "Plaster", R(0, 0, 2, 4));
            f.Room("registry", 1, "Wood", "Plaster", "Plaster", R(2, 0, 3, 4));
            f.Room("canteen", 2, "TileFloor", "TileWall", "Plaster", R(8, 0, 5, 4));
            f.Room("stairsW", 2, "Concrete", "PaintGreen", "Plaster", R(0, 5, 2, 4));
            f.Room("ward3", 2, "Wood", "PaintGreen", "Plaster", R(2, 5, 2, 4));
            f.Room("ward4", 0, "Wood", "PaintGreen", "Plaster", R(4, 5, 2, 4));
            f.Room("bath", 2, "TileFloor", "TileWall", "TileWall", R(6, 5, 2, 4));
            f.Room("proc", 1, "TileFloor", "TileWall", "Plaster", R(8, 5, 2, 4));
            f.Room("closet", 0, "Concrete", "Plaster", "Plaster", R(10, 5, 1, 4)).windows = false;
            f.Room("stairsE", 2, "Concrete", "PaintGreen", "Plaster", R(11, 5, 2, 4));
            f.Stair(0, 6, 1); f.Stair(12, 6, 11);

            f.Door(6, 0, false, "a_main");
            f.Door(1, 4, false, "a_w1"); f.Door(5, 1, true, "a_reg"); f.Door(8, 2, true, "a_can"); f.Door(11, 4, false, "a_can2");
            f.Door(1, 5, false, "a_sw"); f.Door(11, 5, false, "a_se"); f.Door(10, 5, false, "a_closet"); f.Door(3, 5, false, "a_w3"); f.Door(4, 5, false, "a_w4"); f.Door(7, 5, false, "a_bath"); f.Door(8, 5, false, "a_proc");
            f.Door(4, 7, true, "a_34"); f.Gap(8, 7, true);

            // холл
            f.Prop("Desk", 7, 0, 'E', 0.1f); f.Prop("Chair", 7, 0, 'C', 0f, 0f, 200f); f.Prop("Wheelchair", 5, 0, 'C', -0.5f, 0.2f, 40f);
            f.Prop("Radiator", 5, 3, 'W'); f.Prop("Wheelchair", 3, 4, 'C', 0.3f, 0.8f, 100f); f.Prop("Radiator", 12, 4, 'E'); f.Prop("Wardrobe", 9, 4, 'N', 0.4f);
            f.Prop("Bed", 1, 4, 'N', 0.7f, 0f, 90f); f.Prop("Bars", 0, 4, 'X');
            // палата 1
            for (int z = 0; z < 4; z++) f.Prop("Bed", 0, z, 'W', z == 2 ? 0.3f : 0f);
            f.Prop("Bed", 1, 0, 'E'); f.Prop("Wardrobe", 1, 2, 'E'); f.Prop("Chair", 1, 1, 'C', 0.2f, -0.4f, 130f);
            // регистратура
            f.Prop("Shelf", 2, 0, 'W'); f.Prop("Shelf", 2, 1, 'W'); f.Prop("Shelf", 2, 2, 'W'); f.Prop("Shelf", 3, 3, 'N', -0.4f); f.Prop("Desk", 3, 0, 'S', 0.3f); f.Prop("Chair", 3, 1, 'C', 0.2f, -0.6f, 10f);
            f.Prop("Shelf", 4, 3, 'N'); f.Prop("Cabinet", 4, 0, 'E');
            // столовая
            f.Prop("Table", 9, 1, 'C', 0f, 0.4f); f.Prop("Table", 9, 2, 'C', 0.2f, 0.5f, 8f); f.Prop("Table", 11, 1, 'C', 0f, 0.4f, -5f); f.Prop("Chair", 9, 0, 'C', 0f, 0.5f, 180f);
            f.Prop("Chair", 11, 0, 'C', 0.5f, 0.4f, 160f); f.Prop("Chair", 10, 2, 'C', 0.4f, 0f, 70f); f.Prop("Wardrobe", 12, 2, 'E'); f.Prop("Sink", 12, 0, 'E'); f.Prop("Cabinet", 12, 3, 'E', 0.5f); f.Prop("Shelf", 8, 0, 'W');
            // палаты севера
            f.Prop("Bed", 2, 5, 'W'); f.Prop("Bed", 3, 8, 'E', 0.2f); f.Prop("Bed", 2, 8, 'W', 0.4f); f.Prop("Chair", 2, 6, 'C', 0.4f, 0.4f, 210f); f.Prop("Screen", 3, 6, 'C', 0.3f, 0f, 80f);
            f.Prop("Bed", 5, 5, 'E'); f.Prop("Bed", 5, 7, 'E'); f.Prop("Bed", 4, 8, 'W', 0.3f); f.Prop("Wardrobe", 5, 8, 'N', 0.2f);
            f.Prop("Sink", 6, 5, 'W'); f.Prop("Sink", 6, 6, 'W'); f.Prop("Toilet", 6, 8, 'N', -0.3f); f.Prop("Toilet", 7, 8, 'N'); f.Prop("Radiator", 7, 6, 'E');
            f.Prop("OpTable", 9, 7, 'C', -0.2f, 0f, 90f); f.Prop("IVStand", 9, 6, 'C', 0.4f, 0.5f); f.Prop("Cabinet", 8, 8, 'N', -0.2f); f.Prop("Cabinet", 9, 8, 'N'); f.Prop("Table", 9, 5, 'E', 0.4f); f.Prop("Screen", 8, 6, 'C', 0f, 0.2f, 15f);
            f.Prop("Crate", 10, 8, 'C', 0f, 0.7f, 12f); f.Prop("Barrel", 10, 7, 'C', -0.8f, 0.9f); f.Prop("Shelf", 10, 7, 'E'); f.Prop("Doll", 10, 8, 'C', 0f, 0.7f, 180f, 0.73f);
            // мрак
            f.Prop("Pipes", 1, 4, 'N'); f.Prop("Pipes", 8, 4, 'S'); f.Prop("Pipes", 9, 4, 'S'); f.Prop("Gurney", 4, 4, 'C', 0f, -1.08f, 90f); f.Prop("Rubble", 6, 3, 'C', -1.0f, 0.6f); f.Prop("BodyBag", 7, 6, 'C', 0.5f, 0.9f, 100f);
            f.Prop("#BloodDrag", 6, 4, 'C', 0f, 0.2f, 90f); f.Prop("#BloodDrag", 8, 4, 'C', 0f, 0.1f, 84f); f.Prop("#Blood1", 9, 7, 'C', 0f, 0f); f.Prop("#Blood1", 1, 2, 'C', -0.4f, 0f, 50f); f.Prop("#Papers", 3, 1, 'C', 0f, 0.3f); f.Prop("#Papers", 6, 1, 'C', 0.4f, 0f, 70f); f.Prop("#Blood1", 7, 7, 'C', 0.2f, 0f, 20f);
            f.Prop("@Hands", 5, 5, 'W'); f.Prop("@BloodSplat", 8, 7, 'E'); f.Prop("@Hands", 10, 4, 'S', 0.3f); f.Prop("@BloodSplat", 7, 5, 'W', 0f, 0f, 0f, -0.2f);
            // надписи
            f.Prop("@Writing67", 3, 7, 'E', -0.4f); f.Prop("@WritingBack", 1, 6, 'E', 0.4f);

            f.Item("pickup", "Flashlight", "a_flash", "flashlight", "Фонарик", 7, 0, 1.0f, 0.3f, 0.81f, 60f).line = "Батарейки почти полные. Странно для заброшенного места.";
            f.Item("pickup", "Folder", "a_map", "map", "Карта острова", 9, 5, 1.0f, 0.6f, 0.78f, 80f).line = "Три сектора: A, B и C. И лодочный сарай на юге.";
            var list = f.Item("note", "Folder", "a_list", "list", "Список пациентов", 3, 0, 0.2f, -1.0f, 0.79f, 185f);
            list.text = "СПИСОК ПАЦИЕНТОВ\n\n1. Абрамов И. П.\n2. Белова А. С.\n3. Вешняков О. Л.\n...\n64. Щукин Р. Д.\n65. Юрьева Т. М.\n66. Яковлев Н. Н.\n\nБольше имён нет. Шестьдесят шесть строк.\nПациента 67 не существует.";
            var n1 = f.Item("note", "Note", "a_note1", "", "Записка у койки", 1, 0, 0.3f, 0.75f, 0.0f, 20f);
            n1.text = "Чай на посту ещё тёплый.\n\nОни говорят, что здесь никого нет. Но каждое утро кто-то меняет мне бинты.\n\nКогда идёт она, слышен стук каблуков. Прячься в шкаф и не дыши.";
            f.Item("pickup", "Medkit", "a_med1", "medkit", "Аптечка", 9, 5, 1.05f, -0.1f, 0.78f, 15f);
            f.Item("pickup", "Battery", "a_bat1", "battery", "Батарейки", 9, 2, 0.6f, 0.5f, 0.79f);
            f.Item("pickup", "Battery", "a_bat2", "battery", "Батарейки", 4, 6, 0.6f, 0.4f, 0.02f);
            return f;
        }

        // сектор A, второй этаж: палаты и водолечебница
        public static FloorPlan SectorA2()
        {
            var f = new FloorPlan { W = 13, H = 9 };
            f.Room("cor", 2, "TileFloor", "PaintGreen", "Plaster", R(0, 4, 13, 1));
            f.Room("dorm", 0, "Wood", "PaintGreen", "Plaster", R(0, 0, 4, 4));
            f.Room("day", 2, "Wood", "Wood", "Plaster", R(4, 0, 5, 4));
            f.Room("hydro", 2, "TileFloor", "TileWall", "TileWall", R(9, 0, 4, 4));
            f.Room("stairsW", 0, "Concrete", "PaintGreen", "Plaster", R(0, 5, 2, 4));
            f.Room("iso1", 0, "Concrete", "Concrete", "Plaster", R(2, 5, 1, 4));
            f.Room("iso2", 2, "Concrete", "Concrete", "Plaster", R(3, 5, 1, 4));
            f.Room("iso3", 0, "Concrete", "Concrete", "Plaster", R(4, 5, 1, 4));
            f.Room("library", 1, "Wood", "Wood", "Plaster", R(5, 5, 3, 4));
            f.Room("shock", 2, "TileFloor", "TileWall", "TileWall", R(8, 5, 3, 4));
            f.Room("stairsE", 2, "Concrete", "PaintGreen", "Plaster", R(11, 5, 2, 4));
            f.Stair(0, 6, 1); f.Stair(12, 6, 11);
            f.Door(1, 5, false, "a2_sw"); f.Door(11, 5, false, "a2_se"); f.Door(2, 4, false, "a2_dorm"); f.Door(6, 4, false, "a2_day"); f.Door(10, 4, false, "a2_hyd");
            f.Door(2, 5, false, "a2_i1", true); f.Door(3, 5, false, "a2_i2", true); f.Door(4, 5, false, "a2_i3", true); f.Door(6, 5, false, "a2_lib"); f.Door(9, 5, false, "a2_shk", true);
            f.Door(4, 1, true, "a2_dd"); f.Door(9, 1, true, "a2_dh"); f.Gap(8, 7, true);

            f.Prop("Gurney", 8, 4, 'C', 0f, 1.08f, 90f); f.Prop("Wheelchair", 5, 4, 'C', 0f, 0.9f, 70f); f.Prop("Wardrobe", 7, 4, 'N', 0.6f); f.Prop("Radiator", 12, 4, 'E'); f.Prop("Rubble", 0, 4, 'C', -0.6f, -0.4f); f.Prop("Pipes", 4, 4, 'S'); f.Prop("Pipes", 5, 4, 'S'); f.Prop("Pipes", 10, 4, 'N');
            for (int z = 0; z < 4; z++) { f.Prop("Bed", 0, z, 'W', z == 1 ? 0.35f : 0f); if (z != 1) f.Prop("Bed", 3, z, 'E', z == 2 ? -0.3f : 0f); }
            f.Prop("Bed", 1, 0, 'S', 0.6f); f.Prop("Bed", 2, 0, 'S', 0.3f); f.Prop("Doll", 0, 2, 'C', -0.4f, -0.1f, 90f, 0.6f); f.Prop("Candle", 1, 2, 'C', 0.6f, 0f); f.Prop("Wardrobe", 1, 3, 'N', -0.5f); f.Prop("BodyBag", 2, 3, 'C', 0.9f, 1.2f, 90f);
            f.Prop("Piano", 5, 0, 'S'); f.Prop("Chair", 5, 0, 'C', 0f, 0.2f, 180f); f.Prop("Gramophone", 7, 1, 'C', 0f, 0.4f, 200f, 0.78f); f.Prop("Table", 7, 1, 'C', 0f, 0f); f.Prop("Chair", 7, 1, 'C', -1.2f, 0.4f, 80f); f.Prop("Chair", 6, 2, 'C', 0f, 0.3f, 160f); f.Prop("Chair", 5, 2, 'C', 0.3f, 0.5f, 200f); f.Prop("Chair", 7, 3, 'C', 0.2f, 0f, 20f);
            f.Prop("Bookcase", 4, 3, 'W', -0.4f); f.Prop("Wardrobe", 8, 3, 'E', -0.2f); f.Prop("Curtain", 5, 0, 'S'); f.Prop("Curtain", 7, 0, 'S'); f.Prop("Doll", 5, 0, 'C', -0.5f, -1.05f, 0f, 1.3f); f.Prop("Clock", 4, 2, 'W', 0f, 0f, 0f, 2.1f); f.Prop("Cobweb", 4, 0, 'X');
            f.Prop("Bathtub", 9, 0, 'S', 0.2f); f.Prop("Bathtub", 11, 0, 'S', -0.3f); f.Prop("Bathtub", 12, 1, 'E', 0.4f); f.Prop("Bathtub", 12, 3, 'E', 0f); f.Prop("Sink", 9, 3, 'W', 0.2f); f.Prop("Sink", 9, 2, 'W', 0f); f.Prop("StretcherTray", 11, 3, 'N'); f.Prop("Pipes", 11, 0, 'S'); f.Prop("Pipes", 9, 0, 'S'); f.Prop("Wardrobe", 12, 0, 'E', -0.4f);
            f.Prop("Bed", 2, 8, 'N'); f.Prop("Bed", 3, 8, 'N'); f.Prop("Bed", 4, 8, 'N', 0.1f); f.Prop("Toilet", 2, 6, 'W'); f.Prop("Toilet", 3, 6, 'E'); f.Prop("Toilet", 4, 6, 'W'); f.Prop("Candle", 4, 7, 'C', 0.9f, -0.6f);
            for (int z = 5; z < 9; z++) f.Prop("Bookcase", 5, z, 'W', z == 5 ? 0.5f : 0f);
            f.Prop("Bookcase", 6, 7, 'C', 0.2f, 0f, 90f); f.Prop("Bookcase", 6, 8, 'N', 0f); f.Prop("Table", 7, 5, 'E', 0.4f); f.Prop("DeskLamp", 7, 5, 'C', 1.1f, 0.7f, 250f, 0.775f); f.Prop("Wardrobe", 7, 8, 'E', 0.2f);
            f.Prop("ShockChair", 9, 8, 'N', 0f, 0.7f); f.Prop("OpLamp", 9, 7, 'T'); f.Prop("StretcherTray", 10, 7, 'E'); f.Prop("Cabinet", 10, 8, 'E'); f.Prop("FileCab", 8, 5, 'W', -0.4f); f.Prop("Gurney", 8, 8, 'N', -0.4f); f.Prop("Sink", 10, 5, 'E');
            f.Prop("#BloodDrag", 7, 4, 'C', 0f, 0f, 90f); f.Prop("#BloodDrag", 9, 4, 'C', 0f, 0.1f, 86f); f.Prop("#Blood1", 9, 7, 'C', 0f, 0.2f); f.Prop("#Blood1", 3, 6, 'C', 0f, 0f, 30f); f.Prop("#Blood1", 11, 1, 'C', 0f, 0f, 60f); f.Prop("#Papers", 6, 6, 'C', 0f, 0f); f.Prop("#Papers", 7, 2, 'C', 0f, 0f, 45f);
            f.Prop("@Writing67", 3, 7, 'E'); f.Prop("@Hands", 2, 7, 'E'); f.Prop("@Hands", 4, 7, 'W'); f.Prop("@BloodSplat", 10, 6, 'E'); f.Prop("@BloodSplat", 9, 3, 'N', 0.3f); f.Prop("@WritingRun", 8, 4, 'S', -0.4f);

            f.Item("pickup", "Key", "a_okey", "officeKey", "Ключ от кабинета главврача", 11, 3, 0.1f, 1.1f, 0.83f, 30f).line = "На бирке: «Главврач, третий этаж».";
            var n = f.Item("note", "Note", "a2_note", "", "Режим водолечения", 11, 3, -0.2f, 1.15f, 0.83f, 15f);
            n.text = "Вода 9 градусов. Не вынимать раньше часа.\n\nПациент 23 просил сказать ему, как его зовут.\nСказали: двадцать третий.\n\nПросил ещё раз. Добавить полчаса.";
            var m = f.Item("note", "Folder", "a2_diary", "", "Дневник из библиотеки", 7, 5, 0.9f, 0.1f, 0.79f, 260f);
            m.text = "Высокий с третьего этажа раньше был учителем музыки. Теперь он не говорит, только ходит и слушает.\n\nЖенщина из общей палаты кричит, когда видит чужих. На крик приходят остальные. Не попадайся ей на глаза.\n\nА того, кто ползает, я слышу под кроватью.";
            f.Item("pickup", "Battery", "a2_bat", "battery", "Батарейки", 7, 1, 0.6f, 0.4f, 0.78f);
            f.Item("pickup", "Medkit", "a2_med", "medkit", "Аптечка", 10, 7, 1.1f, 0.15f, 0.83f, 80f);
            return f;
        }

        // сектор A, третий этаж: администрация
        public static FloorPlan SectorA3()
        {
            var f = new FloorPlan { W = 13, H = 9 };
            f.Room("cor", 2, "Wood", "Wood", "Plaster", R(0, 4, 13, 1));
            f.Room("staff", 0, "Wood", "PaintGreen", "Plaster", R(0, 0, 5, 4));
            f.Room("archive", 2, "Wood", "Plaster", "Plaster", R(5, 0, 4, 4));
            f.Room("office", 1, "Wood", "Wood", "Plaster", R(9, 0, 4, 4));
            f.Room("stairsW", 0, "Concrete", "PaintGreen", "Plaster", R(0, 5, 2, 4));
            f.Room("attic", 0, "Wood", "Brick", "Brick", R(2, 5, 4, 4));
            f.Room("observe", 2, "TileFloor", "TileWall", "Plaster", R(6, 5, 2, 4));
            f.Room("ward", 2, "Wood", "PaintGreen", "Plaster", R(8, 5, 3, 4));
            f.Room("stairsE", 2, "Concrete", "PaintGreen", "Plaster", R(11, 5, 2, 4));
            f.Door(1, 5, false, "a3_sw"); f.Door(11, 5, false, "a3_se"); f.Door(2, 4, false, "a3_staff"); f.Door(6, 4, false, "a3_arch");
            var o = f.Door(10, 4, false, "a_office"); o.key = "officeKey"; o.line = "Кабинет главврача. Заперто. Ключ искать в водолечебнице на втором этаже."; o.unlock = "Ключ подошёл.";
            f.Door(3, 5, false, "a3_attic"); f.Door(7, 5, false, "a3_obs"); f.Door(9, 5, false, "a3_ward"); f.Door(5, 2, true, "a3_sa"); f.Gap(6, 7, true);

            f.Prop("Wheelchair", 8, 4, 'C', 0f, 0.7f, 250f); f.Prop("Wardrobe", 5, 4, 'N', -0.2f); f.Prop("Rubble", 4, 4, 'C', 0.4f, -0.8f); f.Prop("FileCab", 8, 4, 'S', 0.6f); f.Prop("Clock", 12, 4, 'E', 0f, 0f, 0f, 2.1f); f.Prop("Candle", 12, 4, 'C', 1f, 0.9f);
            f.Prop("Bed", 0, 0, 'W'); f.Prop("Bed", 0, 2, 'W'); f.Prop("Bed", 4, 0, 'E'); f.Prop("Wardrobe", 0, 3, 'W', 0.3f); f.Prop("Table", 2, 1, 'C', 0f, 0f, 12f); f.Prop("Chair", 2, 1, 'C', 0.2f, -0.6f, 10f); f.Prop("Chair", 3, 2, 'C', 0f, 0f, 120f); f.Prop("Bookcase", 2, 0, 'S', 0.4f); f.Prop("Candle", 2, 1, 'C', 0.3f, 0.35f, 0f, 0.775f); f.Prop("Radiator", 1, 0, 'S'); f.Prop("Doll", 0, 0, 'C', -0.6f, 0f, 90f, 0.58f);
            for (int x = 5; x < 9; x++) f.Prop("FileCab", x, 0, 'S', -0.8f); f.Prop("Shelf", 6, 2, 'C', 0f, 0f, 90f); f.Prop("Shelf", 7, 2, 'C', 0.5f, 0f, 90f); f.Prop("Desk", 8, 3, 'E', -0.3f); f.Prop("Typewriter", 8, 3, 'C', 1.0f, -0.3f, 270f, 0.78f); f.Prop("Chair", 8, 3, 'C', 0f, -0.3f, 90f); f.Prop("Wardrobe", 5, 3, 'N', 0.2f); f.Prop("Board", 7, 3, 'N', 0f, 0f, 0f, 1.0f);
            f.Prop("Desk", 11, 3, 'N', 0f, 1.1f, 180f); f.Prop("Chair", 11, 3, 'C', 0f, 0.7f, 0f); f.Prop("Bookcase", 12, 1, 'E'); f.Prop("Bookcase", 12, 2, 'E'); f.Prop("Bookcase", 12, 0, 'E', 0.3f); f.Prop("Wardrobe", 9, 3, 'W', 0.3f); f.Prop("Phone", 11, 3, 'C', 0.95f, -0.2f, 200f, 0.78f); f.Prop("DeskLamp", 11, 3, 'C', -0.62f, -0.1f, 0f, 0.78f); f.Prop("Curtain", 9, 0, 'S'); f.Prop("Curtain", 11, 0, 'S'); f.Prop("Gramophone", 9, 0, 'C', -0.8f, -0.9f, 30f, 0.0f); f.Prop("Clock", 12, 3, 'E', 0f, 0f, 0f, 2.1f); f.Prop("Chair", 10, 1, 'C', 0.2f, 0f, 0f);
            f.Prop("Crate", 2, 8, 'C', -0.7f, 0.8f, 10f); f.Prop("Crate", 3, 8, 'C', -0.5f, 0.7f, 40f); f.Prop("Rubble", 4, 7, 'C', 0f, 0.4f); f.Prop("Rubble", 2, 6, 'C', -0.2f, 0f); f.Prop("Doll", 2, 8, 'C', -0.7f, 0.7f, 180f, 0.73f); f.Prop("Doll", 3, 8, 'C', -0.3f, 0.7f, 170f, 0.73f); f.Prop("Doll", 4, 8, 'C', 0f, 1.1f, 190f); f.Prop("Doll", 4, 8, 'C', 0.4f, 1.0f, 200f); f.Prop("Candle", 4, 8, 'C', 0.2f, 0.4f); f.Prop("Bed", 5, 8, 'N', 0.3f); f.Prop("Wardrobe", 5, 5, 'E', 0.2f); f.Prop("Barrel", 2, 5, 'C', -0.9f, 0.6f);
            f.Prop("Chair", 6, 7, 'C', 0.4f, 0f, 90f); f.Prop("Cabinet", 7, 8, 'N'); f.Prop("StretcherTray", 6, 8, 'N'); f.Prop("ShockChair", 7, 7, 'E', -0.3f, 0.4f);
            f.Prop("Bed", 8, 8, 'N', -0.3f); f.Prop("Bed", 9, 8, 'N'); f.Prop("Bed", 10, 8, 'N', 0.3f); f.Prop("Wardrobe", 10, 6, 'E'); f.Prop("Screen", 8, 6, 'C', 0f, 0f, 70f); f.Prop("IVStand", 9, 7, 'C', 0.8f, 0.3f);
            f.Prop("#Blood1", 9, 7, 'C', 0f, 0f); f.Prop("#BloodDrag", 10, 4, 'C', 0f, 0f, 92f); f.Prop("#Papers", 6, 1, 'C', 0f, 0f, 20f); f.Prop("#Papers", 7, 1, 'C', 0f, 0f, 80f); f.Prop("#Papers", 10, 2, 'C', 0f, 0f); f.Prop("#Blood1", 7, 6, 'C', 0f, 0f);
            f.Prop("@WritingBack", 4, 8, 'N', 0f, 0f, 0f, 0.2f); f.Prop("@Hands", 6, 6, 'W'); f.Prop("@Writing67", 3, 0, 'S', 0f); f.Prop("@BloodSplat", 9, 8, 'N', 0.5f, 0f, 0f, 0.4f);

            f.Item("pickup", "Key", "a_keyb", "keyB", "Ключ от сектора B", 11, 3, 0.45f, -0.3f, 0.79f, 100f).line = "Сектор B. Западный корпус.";
            var d1 = f.Item("note", "Note", "a_doc", "", "Приказ главврача", 11, 3, -0.4f, -0.35f, 0.79f, 170f); d1.document = true;
            d1.text = "ПРИКАЗ № 12\n\nС сегодняшнего дня лечебница считается закрытой. Для материка.\n\nСвет в окнах не зажигать. Катера встречать на пристани. Каждый, кто поставит подпись в журнале, зачисляется на лечение.\n\nРодственникам не сообщать.";
            var n = f.Item("note", "Folder", "a3_note", "", "Записка архивариуса", 8, 3, 1.0f, 0.15f, 0.79f, 275f);
            n.text = "Папок шестьдесят шесть. Проверял дважды.\n\nСегодня принесли пустую, с номером 67. Велели поставить на полку заранее.\n\nСпросил: чья? Ответили: он ещё не приехал.";
            f.Item("pickup", "Battery", "a3_bat", "battery", "Батарейки", 2, 1, -0.4f, 0.4f, 0.78f);
            f.Item("pickup", "Medkit", "a3_med", "medkit", "Аптечка", 6, 8, 0.1f, 1.1f, 0.83f, 15f);
            return f;
        }

        // ---------------- СЕКТОР B ----------------
        public static FloorPlan SectorB()
        {
            var f = new FloorPlan { W = 12, H = 10 };
            f.Room("cor", 3, "TileFloor", "TileWall", "Plaster", R(0, 2, 12, 1), R(0, 7, 12, 1), R(0, 3, 1, 4), R(11, 3, 1, 4), R(5, 0, 2, 2));
            f.Room("stairs1", 3, "Concrete", "TileWall", "Plaster", R(1, 3, 2, 4)).windows = false;
            f.Room("archive", 2, "Wood", "Plaster", "Plaster", R(3, 3, 2, 4)).windows = false;
            f.Room("proc", 2, "TileFloor", "TileWall", "TileWall", R(5, 3, 2, 4)).windows = false;
            f.Room("gen", 2, "Concrete", "Concrete", "Concrete", R(7, 3, 2, 4)).windows = false;
            f.Room("stairs2", 3, "Concrete", "TileWall", "Plaster", R(9, 3, 2, 4)).windows = false;
            f.Stair(1, 4, 2); f.Stair(10, 4, 9);
            f.Room("wardS1", 0, "Wood", "PaintGreen", "Plaster", R(0, 0, 3, 2));
            f.Room("store", 2, "Concrete", "Plaster", "Plaster", R(3, 0, 2, 2));
            f.Room("wardS2", 3, "Wood", "PaintGreen", "Plaster", R(7, 0, 3, 2));
            f.Room("dress", 0, "TileFloor", "TileWall", "Plaster", R(10, 0, 2, 2));
            f.Room("nurse", 1, "Wood", "PaintGreen", "Plaster", R(0, 8, 3, 2));
            f.Room("op", 1, "TileFloor", "TileWall", "TileWall", R(3, 8, 4, 2));
            f.Room("wardN", 3, "Wood", "PaintGreen", "Plaster", R(7, 8, 3, 2));
            f.Room("laundry", 2, "Concrete", "TileWall", "Plaster", R(10, 8, 2, 2));

            var m = f.Door(5, 0, false, "b_main", true); m.key = "keyB"; m.line = "Сектор B заперт. Нужен ключ из главного корпуса."; m.unlock = "Открылось. Слышен стук каблуков...";
            f.Door(4, 7, false, "b_arch1"); f.Door(3, 3, false, "b_arch2"); f.Door(6, 3, false, "b_proc1"); f.Door(6, 7, false, "b_proc2");
            f.Door(2, 3, false, "b_s1a"); f.Door(2, 7, false, "b_s1b"); f.Door(9, 3, false, "b_s2a"); f.Door(9, 7, false, "b_s2b");
            f.Door(7, 3, false, "b_gen1", true); f.Door(8, 7, false, "b_gen2", true);
            f.Door(1, 2, false, "b_s1"); f.Door(4, 2, false, "b_store"); f.Door(8, 2, false, "b_s2"); f.Door(10, 2, false, "b_dress");
            f.Door(1, 8, false, "b_nurse"); f.Door(4, 8, false, "b_op"); f.Door(8, 8, false, "b_n"); f.Door(11, 8, false, "b_laun");
            f.Door(3, 9, true, "b_no"); f.Gap(10, 9, true); f.Gap(10, 1, true);

            f.Prop("Wheelchair", 6, 1, 'C', 0.7f, 0.2f, 240f); f.Prop("Wardrobe", 0, 5, 'W'); f.Prop("Wardrobe", 8, 2, 'N', 0.3f); f.Prop("Wardrobe", 11, 6, 'E'); f.Prop("Wardrobe", 3, 7, 'S');
            f.Prop("Radiator", 0, 3, 'W'); f.Prop("Gurney", 5, 2, 'C', 0f, 1.08f, 90f); f.Prop("IVStand", 8, 7, 'C', 0f, 1.0f); f.Prop("Crate", 1, 2, 'N', 0f, 0.5f);
            f.Prop("Shelf", 3, 6, 'W'); f.Prop("Shelf", 3, 5, 'W'); f.Prop("Shelf", 4, 4, 'E'); f.Prop("Shelf", 4, 3, 'E'); f.Prop("FileCab", 3, 4, 'W', 0.6f); f.Prop("FileCab", 3, 4, 'W', 0f); f.Prop("Desk", 4, 5, 'E', 0.4f); f.Prop("Chair", 4, 5, 'C', -0.3f, 0.4f, 90f);
            f.Prop("OpTable", 5, 5, 'C', 0.5f, 0f); f.Prop("OpLamp", 5, 5, 'T', 0.5f); f.Prop("Cabinet", 5, 4, 'W'); f.Prop("Cabinet", 5, 6, 'W'); f.Prop("StretcherTray", 6, 5, 'E'); f.Prop("Screen", 5, 3, 'C', 0f, 0.5f, 20f); f.Prop("Sink", 6, 4, 'E'); f.Prop("IVStand", 5, 6, 'C', 0.9f, 0.2f);
            f.Prop("Generator", 7, 5, 'C', 0.6f, 0.4f, 180f); f.Prop("Barrel", 8, 3, 'C', 0.9f, -0.8f); f.Prop("Barrel", 8, 3, 'C', 0.2f, -0.9f); f.Prop("Crate", 7, 6, 'C', -0.8f, 0.8f, 12f); f.Prop("Wardrobe", 7, 4, 'W', 0.2f); f.Prop("Pipes", 7, 6, 'N'); f.Prop("Pipes", 8, 4, 'E');
            f.Prop("Bed", 0, 0, 'W'); f.Prop("Bed", 0, 1, 'W'); f.Prop("Bed", 2, 0, 'E'); f.Prop("Wardrobe", 2, 1, 'E');
            f.Prop("Shelf", 3, 0, 'W'); f.Prop("Shelf", 4, 0, 'S'); f.Prop("Crate", 3, 1, 'C', -0.8f, 0.4f); f.Prop("Barrel", 4, 0, 'C', 0.9f, 0.6f);
            f.Prop("Bed", 7, 0, 'W'); f.Prop("Bed", 9, 0, 'S', 0f); f.Prop("Chair", 8, 0, 'C', 0f, 0.2f, 30f); f.Prop("Wardrobe", 7, 1, 'W');
            f.Prop("Cabinet", 11, 0, 'E'); f.Prop("Table", 11, 1, 'E'); f.Prop("Sink", 10, 0, 'S');
            f.Prop("Desk", 0, 9, 'W', 0f); f.Prop("Chair", 0, 9, 'C', 0.4f, 0f, 90f); f.Prop("Bed", 1, 9, 'N', 0.5f); f.Prop("Cabinet", 2, 8, 'E', 0f); f.Prop("Wardrobe", 0, 8, 'W', -0.5f);
            f.Prop("OpTable", 5, 9, 'C', 0f, -0.2f, 90f); f.Prop("OpLamp", 5, 9, 'T'); f.Prop("Cabinet", 6, 8, 'E'); f.Prop("Table", 5, 9, 'N', 0.2f); f.Prop("IVStand", 4, 9, 'C', 0.2f, 0.8f);
            f.Prop("Bed", 7, 9, 'N'); f.Prop("Bed", 8, 9, 'N'); f.Prop("Bed", 9, 9, 'N', -0.3f); f.Prop("Wardrobe", 9, 8, 'E');
            f.Prop("Sink", 11, 9, 'E'); f.Prop("Shelf", 11, 9, 'N', -0.4f); f.Prop("Barrel", 10, 9, 'C', -0.5f, 0.9f); f.Prop("Table", 11, 8, 'E', -0.2f);
            f.Prop("Gurney", 4, 1, 'E', 0f); f.Prop("BodyBag", 10, 7, 'C', 0.9f, 1.2f, 90f); f.Prop("BodyBag", 11, 4, 'C', 0.9f, 1.0f, 178f); f.Prop("Pipes", 1, 7, 'N'); f.Prop("Pipes", 6, 2, 'S'); f.Prop("Rubble", 11, 2, 'C', 0.5f, -0.6f); f.Prop("Doll", 8, 0, 'C', 0f, 0.2f, 0f, 0.47f);
            f.Prop("#BloodDrag", 5, 1, 'C', 0.4f, 0f, 4f); f.Prop("#BloodDrag", 4, 7, 'C', 0f, 0f, 90f); f.Prop("#BloodDrag", 7, 7, 'C', 0f, 0.2f, 88f); f.Prop("#Blood1", 5, 5, 'C', 0.6f, 0f); f.Prop("#Blood1", 5, 9, 'C', 0f, -0.6f, 40f); f.Prop("#Blood1", 8, 2, 'C', 0f, 0f, 70f); f.Prop("#Papers", 4, 4, 'C', -0.6f, 0f); f.Prop("#Blood1", 11, 1, 'C', -0.4f, 0f, 20f);
            f.Prop("@Hands", 6, 3, 'E'); f.Prop("@BloodSplat", 4, 8, 'W', 0f); f.Prop("@Hands", 11, 6, 'E', -1.0f); f.Prop("@BloodSplat", 6, 6, 'E', 0.2f); f.Prop("@Hands", 1, 0, 'S', 0.6f);
            f.Prop("@Writing67", 0, 6, 'W', 0f); f.Prop("@WritingRun", 4, 2, 'N', -0.9f);

            f.Item("pickup", "Canister", "b_can", "canister", "Канистра топлива", 11, 8, -0.8f, 0.9f, 0f, 20f).line = "Полная. Для лодки хватит.";
            var n = f.Item("note", "Note", "b_note", "", "Записка медсестры", 0, 9, -1.0f, -0.25f, 0.79f, 95f);
            n.text = "Новенького не бить. Он нужен целым.\n\nУвидите в корпусе, не кричите. Я сама. Один укол, и утром он проснётся уже в палате.\n\nКойка 67 застелена.";
            f.Item("pickup", "Medkit", "b_med", "medkit", "Аптечка", 11, 1, 1.0f, 0.2f, 0.78f, 100f);
            f.Item("pickup", "Battery", "b_bat", "battery", "Батарейки", 6, 5, 1.1f, 0.1f, 0.83f);
            f.Item("pickup", "Battery", "b_bat2", "battery", "Батарейки", 2, 0, -0.6f, 0.4f, 0.02f);
            f.Item("generator", "", "b_generator", "", "", 7, 5, 0f, 0f, 0f);
            return f;
        }

        // сектор B, второй этаж: опыты
        public static FloorPlan SectorB2()
        {
            var f = new FloorPlan { W = 12, H = 10 };
            f.Room("cor", 2, "TileFloor", "TileWall", "Plaster", R(0, 2, 12, 1), R(0, 7, 12, 1), R(0, 3, 1, 4), R(11, 3, 1, 4));
            f.Room("stairs1", 0, "Concrete", "TileWall", "Plaster", R(1, 3, 2, 4)).windows = false;
            f.Room("exp", 2, "TileFloor", "TileWall", "TileWall", R(3, 3, 3, 4)).windows = false;
            f.Room("morgue", 2, "TileFloor", "TileWall", "TileWall", R(6, 3, 3, 4)).windows = false;
            f.Room("stairs2", 2, "Concrete", "TileWall", "Plaster", R(9, 3, 2, 4)).windows = false;
            f.Room("wardS", 0, "Wood", "PaintGreen", "Plaster", R(0, 0, 4, 2));
            f.Room("post", 1, "Wood", "PaintGreen", "Plaster", R(4, 0, 4, 2));
            f.Room("tubs", 2, "TileFloor", "TileWall", "TileWall", R(8, 0, 4, 2));
            f.Room("sisters", 1, "Wood", "PaintGreen", "Plaster", R(0, 8, 4, 2));
            f.Room("lecture", 0, "Wood", "Wood", "Plaster", R(4, 8, 5, 2));
            f.Room("pharm", 2, "TileFloor", "Plaster", "Plaster", R(9, 8, 3, 2));
            f.Door(2, 3, false, "b2_s1a"); f.Door(2, 7, false, "b2_s1b"); f.Door(9, 3, false, "b2_s2a"); f.Door(9, 7, false, "b2_s2b");
            f.Door(4, 3, false, "b2_e1", true); f.Door(4, 7, false, "b2_e2", true); f.Door(7, 3, false, "b2_m1", true); f.Door(7, 7, false, "b2_m2", true); f.Gap(6, 5, true);
            f.Door(2, 2, false, "b2_ws"); f.Door(5, 2, false, "b2_post"); f.Door(10, 2, false, "b2_tub"); f.Door(2, 8, false, "b2_sis"); f.Door(6, 8, false, "b2_lec"); f.Door(10, 8, false, "b2_ph"); f.Door(8, 1, true, "b2_pt"); f.Gap(9, 9, true);

            f.Prop("Cage", 3, 6, 'N', -0.4f); f.Prop("Cage", 5, 6, 'N', 0.3f); f.Prop("ShockChair", 3, 4, 'W', 0f, 0.2f); f.Prop("Desk", 5, 3, 'E', 0f); f.Prop("Chair", 5, 3, 'C', -0.2f, 0f, 90f); f.Prop("OpLamp", 4, 4, 'T'); f.Prop("OpTable", 4, 4, 'C', 0f, 0.4f); f.Prop("StretcherTray", 3, 3, 'W'); f.Prop("Doll", 3, 6, 'C', -0.4f, 0.8f, 180f);
            f.Prop("Gurney", 6, 3, 'W', 0.2f); f.Prop("Gurney", 6, 4, 'W', 0.1f); f.Prop("Gurney", 8, 3, 'E'); f.Prop("Gurney", 8, 4, 'E', 0.2f); f.Prop("BodyBag", 6, 6, 'W', 0.6f); f.Prop("BodyBag", 6, 6, 'W', -0.3f); f.Prop("BodyBag", 8, 6, 'E', 0.3f); f.Prop("Wardrobe", 8, 5, 'E', 0.4f); f.Prop("Sink", 6, 6, 'N', 0.6f); f.Prop("Pipes", 8, 6, 'N');
            f.Prop("Bed", 0, 0, 'W'); f.Prop("Bed", 0, 1, 'W'); f.Prop("Bed", 1, 0, 'S', 0.4f); f.Prop("Bed", 3, 0, 'E'); f.Prop("Wardrobe", 3, 1, 'E'); f.Prop("Doll", 1, 0, 'C', 0.4f, -1f, 0f, 0.7f); f.Prop("Wheelchair", 2, 1, 'C', -0.6f, 0f, 30f);
            f.Prop("Desk", 5, 0, 'S'); f.Prop("Chair", 5, 0, 'C', 0f, 0f, 0f); f.Prop("DeskLamp", 5, 0, 'C', 0.55f, -1.05f, 180f, 0.78f); f.Prop("FileCab", 4, 0, 'W'); f.Prop("FileCab", 4, 0, 'W', 0.55f); f.Prop("Phone", 5, 0, 'C', -0.5f, -1.0f, 180f, 0.78f); f.Prop("Bookcase", 7, 0, 'S', 0.2f); f.Prop("Wardrobe", 4, 1, 'W', 0.3f); f.Prop("Clock", 6, 0, 'S', 0f, 0f, 0f, 2.1f); f.Prop("Curtain", 5, 0, 'S');
            f.Prop("Bathtub", 9, 0, 'S', 0f); f.Prop("Bathtub", 11, 0, 'E', 0f); f.Prop("Bathtub", 8, 0, 'W', 0.1f); f.Prop("Sink", 11, 1, 'E', 0.3f); f.Prop("Pipes", 9, 0, 'S'); f.Prop("StretcherTray", 10, 0, 'S', 0.2f);
            f.Prop("Bed", 0, 9, 'W', 0.1f); f.Prop("Bed", 1, 9, 'N', 0.5f); f.Prop("Desk", 3, 9, 'E', 0f); f.Prop("Chair", 3, 9, 'C', 0f, 0f, 90f); f.Prop("Candle", 3, 9, 'C', 1.1f, 0.55f, 0f, 0.785f); f.Prop("Wardrobe", 3, 8, 'E', -0.2f); f.Prop("Doll", 0, 9, 'C', -0.8f, 0.1f, 90f, 0.6f); f.Prop("Curtain", 1, 9, 'N'); f.Prop("Gramophone", 0, 8, 'C', -1.0f, -0.9f, 60f);
            for (int x = 5; x < 9; x++) { f.Prop("Chair", x, 8, 'C', -0.6f, 0.8f, 180f + x * 7f); f.Prop("Chair", x, 9, 'C', 0.3f, 0f, 175f - x * 5f); }
            f.Prop("Board", 4, 9, 'W', 0f, 0f, 0f, 1.0f); f.Prop("Table", 4, 8, 'W', 0.6f); f.Prop("Piano", 8, 9, 'N', 0f); f.Prop("Wardrobe", 5, 9, 'N', 0.4f);
            f.Prop("Cabinet", 11, 8, 'E'); f.Prop("Cabinet", 11, 9, 'E'); f.Prop("Shelf", 9, 8, 'W', -0.3f); f.Prop("Table", 11, 9, 'N', -0.6f);
            f.Prop("Wardrobe", 0, 4, 'W'); f.Prop("Wardrobe", 11, 5, 'E'); f.Prop("Gurney", 7, 2, 'C', 0f, -1.08f, 90f); f.Prop("Rubble", 0, 2, 'C', -0.4f, 0f); f.Prop("Wheelchair", 5, 7, 'C', 0.2f, 0.7f, 90f); f.Prop("Pipes", 3, 2, 'S'); f.Prop("Pipes", 4, 2, 'S'); f.Prop("Pipes", 8, 7, 'S');
            f.Prop("#Blood1", 4, 4, 'C', 0f, 0.3f); f.Prop("#BloodDrag", 7, 5, 'C', 0f, 0f, 0f); f.Prop("#BloodDrag", 7, 6, 'C', 0f, 0f, 5f); f.Prop("#BloodDrag", 7, 7, 'C', 0f, 0f, 90f); f.Prop("#Blood1", 9, 1, 'C', 0f, 0f, 30f); f.Prop("#Blood1", 2, 7, 'C', 0f, 0f, 10f); f.Prop("#Papers", 6, 1, 'C', -0.4f, 0f); f.Prop("#Papers", 6, 9, 'C', 0f, 0f, 60f); f.Prop("#BloodDrag", 2, 2, 'C', 0f, 0f, 90f);
            f.Prop("@Writing67", 4, 6, 'N', 1.4f, 0f, 0f, 0.3f); f.Prop("@Hands", 5, 5, 'W', 0f); f.Prop("@BloodSplat", 3, 5, 'W'); f.Prop("@Hands", 7, 4, 'X'); f.Prop("@WritingRun", 0, 6, 'W'); f.Prop("@BloodSplat", 10, 1, 'S', 1.0f); f.Prop("@Hands", 2, 0, 'S', 0f); f.Prop("@WritingBack", 7, 9, 'N', -0.3f, 0f, 0f, 0.2f);

            f.Item("pickup", "Fuse", "b_fuse", "fuse", "Предохранитель", 5, 3, 1.05f, 0.3f, 0.79f, 40f).line = "Предохранитель от генератора. Целый.";
            f.Item("pickup", "Key", "b_keyc", "keyC", "Ключ от сектора C", 3, 9, 1.0f, -0.35f, 0.79f, 70f).line = "Старый форт на севере. Но там электрический замок.";
            var d = f.Item("note", "Folder", "b_doc", "", "Журнал процедур", 5, 0, 0.0f, -1.0f, 0.79f, 180f); d.document = true;
            d.text = "ЖУРНАЛ ПРОЦЕДУР\n\n№ 61: без сознания 4 дня.\n№ 63: перестал отзываться на имя.\n№ 64: отзывается только на номер. Хороший результат.\n№ 66: готов.\n\nНужен следующий. Письмо отправлено.";
            var n = f.Item("note", "Note", "b2_note", "", "Записка доктора", 5, 3, 1.0f, -0.35f, 0.79f, 280f);
            n.text = "Сестра слишком мягкая. Она их жалеет: один укол, и всё.\n\nМне не нужны послушные. Мне нужно увидеть, на каком дне человек забывает собственное лицо.\n\nМаску не снимаю. Не хочу, чтобы кто-то из них меня вспомнил.";
            f.Item("pickup", "Medkit", "b2_med", "medkit", "Аптечка", 11, 9, -0.6f, 1.0f, 0.78f, 100f);
            f.Item("pickup", "Battery", "b2_bat", "battery", "Батарейки", 5, 0, 0.2f, -0.95f, 0.79f);
            return f;
        }

        // ---------------- СЕКТОР C, верх ----------------
        public static FloorPlan SectorC()
        {
            var f = new FloorPlan { W = 10, H = 10 };
            f.Room("gate", 3, "Concrete", "Rock", "Rock", R(3, 0, 4, 3), R(0, 3, 10, 1));
            f.Room("guard", 3, "Wood", "Rock", "Rock", R(0, 0, 3, 3));
            f.Room("store", 0, "Concrete", "Rock", "Rock", R(7, 0, 3, 3));
            f.Room("chapel", 2, "Wood", "Rock", "Rock", R(0, 4, 4, 6));
            f.Room("stairs", 3, "Concrete", "Rock", "Rock", R(4, 4, 3, 6));
            f.Room("armory", 0, "Concrete", "Rock", "Rock", R(7, 4, 3, 6));
            foreach (var r in f.rooms) r.windows = r.id == "chapel" || r.id == "guard";

            var m = f.Door(4, 0, false, "c_main", true); m.key = "keyC"; m.power = true; m.line = "Сектор C. Нужен ключ."; m.unlock = "Форт открыт. Внутри пахнет водой.";
            f.Door(3, 1, true, "c_guard", true); f.Door(7, 1, true, "c_store", true); f.Door(1, 4, false, "c_ch"); f.Door(5, 4, false, "c_st", true); f.Door(8, 4, false, "c_arm", true);
            f.Gap(4, 8, true); f.Gap(7, 8, true);
            f.holes.Add(5 + 5 * 100); f.holes.Add(5 + 6 * 100);
            f.Stair(4, 5, 5);

            f.Prop("Crate", 6, 0, 'C', 0.7f, -0.6f); f.Prop("Barrel", 6, 1, 'C', 0.9f, 0.2f); f.Prop("Wardrobe", 3, 2, 'W', 0.3f); f.Prop("Wardrobe", 9, 3, 'E'); f.Prop("Crate", 0, 3, 'C', -0.8f, 0f, 10f);
            f.Prop("Desk", 1, 0, 'S'); f.Prop("Chair", 1, 1, 'C', 0f, -0.6f); f.Prop("Bed", 0, 2, 'W'); f.Prop("Shelf", 2, 0, 'E', -0.4f);
            f.Prop("Shelf", 9, 0, 'E'); f.Prop("Shelf", 9, 1, 'E'); f.Prop("Crate", 8, 0, 'C', 0f, -0.7f); f.Prop("Crate", 7, 2, 'C', -0.7f, 0.7f, 30f);
            for (int z = 5; z < 8; z++) { f.Prop("Table", 1, z, 'C', -0.4f, 0.4f, 0f, -0.32f); f.Prop("Table", 2, z, 'C', 0.5f, 0.4f, 0f, -0.32f); }
            f.Prop("Table", 1, 9, 'N', 1.5f, 0.3f); f.Prop("Cross", 1, 9, 'N', 1.5f, 0.1f, 0f, 0.4f); f.Prop("Wardrobe", 3, 9, 'E');
            f.Prop("Gurney", 5, 9, 'N', 0f); f.Prop("BodyBag", 7, 5, 'W', 0f); f.Prop("BodyBag", 7, 6, 'W', 0f); f.Prop("Candle", 1, 9, 'C', 0.8f, 0.7f, 0f, 0.78f); f.Prop("Candle", 1, 9, 'C', 2.1f, 0.7f, 0f, 0.78f); f.Prop("Candle", 0, 8, 'C', 0f, 0.4f); f.Prop("Rubble", 9, 9, 'C', 0f, 0f); f.Prop("Rubble", 2, 3, 'C', 0.4f, 0.9f);
            f.Prop("#BloodDrag", 4, 2, 'C', 0.5f, 0f, 0f); f.Prop("#BloodDrag", 5, 3, 'C', 0f, 0f, 60f); f.Prop("#Blood1", 1, 8, 'C', 1f, 0f); f.Prop("#Blood1", 8, 7, 'C', 0f, 0f); f.Prop("@Hands", 4, 0, 'W', 0.6f); f.Prop("@BloodSplat", 9, 7, 'E', -0.6f); f.Prop("@Writing67", 0, 9, 'N', 0f);
            f.Prop("Crate", 6, 9, 'C', 0.7f, 0.7f);
            f.Prop("Shelf", 9, 5, 'E'); f.Prop("Shelf", 9, 6, 'E'); f.Prop("Crate", 7, 9, 'C', -0.6f, 0.8f); f.Prop("Crate", 8, 9, 'C', 0f, 0.8f, 8f); f.Prop("Wardrobe", 9, 8, 'E');
            f.Prop("@WritingBack", 6, 2, 'E', 0f);

            f.Item("pickup", "Medkit", "c_med", "medkit", "Аптечка", 1, 0, 0.4f, -1.0f, 0.79f, 10f);
            f.Item("pickup", "Battery", "c_bat", "battery", "Батарейки", 1, 0, -0.4f, -1.0f, 0.79f);
            return f;
        }

        // сектор C, второй этаж: казармы, где держали первых пациентов
        public static FloorPlan SectorC2()
        {
            var f = new FloorPlan { W = 10, H = 10 };
            f.Room("cor", 3, "Wood", "Rock", "Rock", R(0, 3, 10, 1));
            f.Room("barracks", 0, "Wood", "Rock", "Rock", R(0, 0, 5, 3));
            f.Room("radio", 1, "Wood", "Rock", "Rock", R(5, 0, 5, 3));
            f.Room("stairs", 2, "Concrete", "Rock", "Rock", R(4, 4, 3, 6));
            f.Room("beds", 2, "Wood", "Rock", "Rock", R(0, 4, 4, 6));
            f.Room("lab", 3, "TileFloor", "TileWall", "Rock", R(7, 4, 3, 6));
            f.Door(5, 4, false, "c2_st"); f.Door(2, 3, false, "c2_bar"); f.Door(7, 3, false, "c2_rad", true); f.Door(1, 4, false, "c2_beds"); f.Door(8, 4, false, "c2_lab", true); f.Gap(4, 8, true); f.Gap(7, 8, true); f.Door(5, 1, true, "c2_br");
            f.Prop("Wardrobe", 0, 3, 'W'); f.Prop("Wardrobe", 9, 3, 'E'); f.Prop("Rubble", 4, 3, 'C', -0.4f, -0.5f); f.Prop("Wheelchair", 6, 3, 'C', 0f, 0.6f, 280f);
            for (int z = 0; z < 3; z++) f.Prop("Bed", 0, z, 'W'); f.Prop("Bed", 2, 0, 'S'); f.Prop("Bed", 4, 0, 'E', 0.2f); f.Prop("Crate", 4, 2, 'C', 0.6f, 0.7f, 20f); f.Prop("Doll", 4, 2, 'C', 0.6f, 0.7f, 210f, 0.73f); f.Prop("Candle", 2, 1, 'C', 0f, 0.6f); f.Prop("Wardrobe", 1, 2, 'N', -0.4f);
            f.Prop("Desk", 6, 0, 'S'); f.Prop("Chair", 6, 0, 'C', 0f, 0f, 0f); f.Prop("DeskLamp", 6, 0, 'C', 0.55f, -1.0f, 180f, 0.78f); f.Prop("Phone", 6, 0, 'C', -0.55f, -1.0f, 180f, 0.78f); f.Prop("Typewriter", 8, 1, 'C', 0f, 0.4f, 0f, 0.775f); f.Prop("Table", 8, 1, 'C', 0f, 0f); f.Prop("Board", 9, 1, 'E', 0f, 0f, 0f, 1.0f); f.Prop("FileCab", 5, 2, 'N', -0.6f); f.Prop("FileCab", 5, 2, 'N', 0f); f.Prop("Wardrobe", 9, 2, 'E', 0.2f); f.Prop("Bookcase", 9, 0, 'S', 0.2f);
            for (int z = 5; z < 10; z++) { f.Prop("Bed", 0, z, 'W'); if (z != 8) f.Prop("Bed", 3, z, 'E'); } f.Prop("Wardrobe", 2, 9, 'N', 0f); f.Prop("Candle", 1, 9, 'C', 0.6f, 1f); f.Prop("IVStand", 1, 7, 'C', 0.4f, 0f);
            f.Prop("OpTable", 8, 6, 'C', 0f, 0f); f.Prop("OpLamp", 8, 6, 'T'); f.Prop("StretcherTray", 9, 6, 'E'); f.Prop("Cabinet", 9, 5, 'E'); f.Prop("Cabinet", 9, 7, 'E'); f.Prop("Gurney", 8, 9, 'N'); f.Prop("Bathtub", 9, 9, 'E', 0f); f.Prop("Sink", 7, 5, 'W'); f.Prop("Wardrobe", 7, 9, 'N', -0.4f); f.Prop("BodyBag", 7, 7, 'C', -0.8f, 0.9f);
            f.Prop("Crate", 6, 9, 'C', 0.7f, 0.8f); f.Prop("Barrel", 6, 5, 'C', 1.0f, -0.6f);
            f.Prop("#Blood1", 8, 6, 'C', 0f, 0f); f.Prop("#BloodDrag", 7, 8, 'C', 0f, 0f, 90f); f.Prop("#BloodDrag", 5, 8, 'C', 0f, 0f, 92f); f.Prop("#Papers", 7, 1, 'C', 0f, 0f); f.Prop("#Blood1", 2, 6, 'C', 0f, 0f, 80f); f.Prop("#Papers", 6, 1, 'C', 0f, 0.3f, 50f);
            f.Prop("@Writing67", 2, 9, 'X'); f.Prop("@Hands", 0, 5, 'X'); f.Prop("@WritingBack", 3, 0, 'S', 0f); f.Prop("@BloodSplat", 9, 6, 'E', 0f, 0f, 0f, 0.5f); f.Prop("@Hands", 6, 7, 'E', 0f);
            var d = f.Item("note", "Folder", "c_doc", "", "Исповедь врача", 6, 0, 0.0f, -1.0f, 0.79f, 180f); d.document = true;
            d.text = "Я подписывал всё, что мне приносили.\n\nМы говорили, что лечим память. На самом деле мы её стирали. Когда человек забывает имя, остаётся только номер.\n\nТех, кто помнит слишком много, забирает Смотритель. Он сам был четвёртым. Он не выносит яркого света.";
            var n = f.Item("note", "Letters", "c2_note", "", "Черновики писем", 8, 1, 0.5f, 0.5f, 0.78f, 20f);
            n.text = "«На острове пропал пациент 64. Найдите его».\n«На острове пропал пациент 65. Найдите его».\n«На острове пропал пациент 67. Найдите его».\n\nПоследний адрес: отдел розыска, капитану Громову.\n\nНа полях: «Он пришлёт лучшего».";
            f.Item("pickup", "Battery", "c2_bat", "battery", "Батарейки", 6, 0, 0.3f, -0.85f, 0.79f);
            f.Item("pickup", "Medkit", "c2_med", "medkit", "Аптечка", 9, 6, 1.1f, 0.15f, 0.83f, 90f);
            return f;
        }

        // ---------------- СЕКТОР C, подвал ----------------
        public static FloorPlan SectorCBasement()
        {
            var f = new FloorPlan { W = 10, H = 10 };
            f.Room("ring", 3, "Concrete", "Concrete", "Concrete", R(1, 7, 8, 2), R(1, 4, 2, 3), R(7, 4, 2, 3), R(1, 3, 8, 1));
            f.Room("ramp", 0, "Concrete", "Concrete", "Concrete", R(5, 5, 1, 2));
            f.Room("cell", 2, "Concrete", "TileWall", "Concrete", R(3, 4, 2, 3));
            f.Room("pump", 0, "Concrete", "Concrete", "Concrete", R(6, 4, 1, 3), R(5, 4, 1, 1));
            f.Room("ward67", 1, "TileFloor", "PaintGreen", "Plaster", R(1, 1, 3, 2));
            f.Room("lab", 3, "TileFloor", "TileWall", "TileWall", R(4, 1, 2, 2));
            f.Room("cells", 2, "Concrete", "Concrete", "Concrete", R(6, 1, 3, 2));
            foreach (var r in f.rooms) r.windows = false;
            f.Gap(5, 7, false);
            f.Door(2, 3, false, "c_67", true); f.Door(4, 3, false, "c_lab", true); f.Door(7, 3, false, "c_cells", true); f.Door(4, 1, true, "c_67lab"); f.Door(3, 5, true, "c_cell", true); f.Door(7, 5, true, "c_pump", true);
            f.noCeiling.Add(5 + 5 * 100); f.noCeiling.Add(5 + 6 * 100);

            f.Prop("Wardrobe", 1, 8, 'N', -0.4f); f.Prop("Wardrobe", 8, 4, 'E'); f.Prop("Barrel", 8, 8, 'C', 0.8f, 0.8f); f.Prop("Crate", 3, 8, 'C', 0f, 0.9f); f.Prop("Wardrobe", 1, 4, 'W'); f.Prop("Wheelchair", 7, 8, 'C', 0f, 0.6f, 160f);
            f.Prop("Bed", 4, 6, 'N', 0.2f); f.Prop("Chair", 3, 6, 'C', 0f, 0f, 70f); f.Prop("OpTable", 4, 4, 'C', 0f, 0.3f, 90f);
            f.Prop("Barrel", 6, 6, 'C', 0.5f, 0.9f); f.Prop("Barrel", 5, 4, 'C', -0.7f, -0.7f);
            f.Prop("Bed", 1, 1, 'W'); f.Prop("Desk", 3, 1, 'S', -0.2f); f.Prop("Chair", 3, 1, 'C', -0.2f, 0f); f.Prop("Table", 2, 1, 'S', -0.1f); f.Prop("Wardrobe", 1, 2, 'W', 0.4f); f.Prop("Radiator", 1, 1, 'S', 0.4f);
            f.Prop("OpTable", 5, 1, 'C', -0.4f, 0.2f); f.Prop("OpLamp", 5, 1, 'T', -0.4f); f.Prop("Cabinet", 5, 2, 'E'); f.Prop("IVStand", 4, 1, 'C', 0.4f, -0.5f); f.Prop("Table", 4, 1, 'S');
            f.Prop("Bed", 8, 1, 'E'); f.Prop("Bed", 6, 1, 'W', -0.3f);
            f.Prop("BodyBag", 1, 7, 'C', -0.8f, 0f); f.Prop("Cage", 8, 2, 'N', 0f); f.Prop("Gurney", 2, 7, 'C', 0f, 1.0f, 90f); f.Prop("Pipes", 4, 8, 'N'); f.Prop("Pipes", 5, 8, 'N'); f.Prop("Pipes", 2, 3, 'S'); f.Prop("Candle", 1, 2, 'C', 0.9f, 0.9f);
            f.Prop("@Hands", 3, 7, 'S', 0f); f.Prop("@BloodSplat", 5, 1, 'S', 0f); f.Prop("@Hands", 1, 5, 'W', 0f); f.Prop("@WritingRun", 8, 6, 'E'); f.Prop("#Blood1", 2, 2, 'C', 0f, 0f); f.Prop("#Blood1", 5, 1, 'C', -0.4f, 0f, 30f);
            f.Prop("@Writing67", 2, 1, 'S', 0f, 0f, 0f, 0.5f);

            var c = f.Item("note", "Folder", "c_card", "", "Карта пациента 67", 3, 1, -0.2f, -1.0f, 0.79f, 180f); c.flag = "truth";
            c.text = "КАРТА ПАЦИЕНТА № 67\n\nНа фотографии вы. Снимок сделан сегодня, на пристани.\n\nДата поступления: сегодня.\nПодпись пациента: ваша.\n\nЭто был не журнал посетителей. Это был журнал приёма.\n\nПациент 67 не пропадал. Он только что приехал.";
            var l = f.Item("note", "Letters", "c_letters", "", "Шестьдесят шесть писем", 2, 1, -0.1f, -0.95f, 0.78f);
            l.text = "«На острове пропал пациент 12. Найдите его».\n«На острове пропал пациент 38. Найдите его».\n«На острове пропал пациент 66. Найдите его».\n\nШестьдесят шесть писем. Одна и та же рука.\n\nВсе они тоже приехали искать.";
            f.Item("pickup", "Key", "c_shed", "shedKey", "Ключ от лодочного сарая", 3, 1, 0.4f, -1.05f, 0.79f, 60f).line = "Лодочный сарай. Это мой выход отсюда.";
            f.Item("pickup", "Battery", "c_bat2", "battery", "Батарейки", 4, 1, 0.5f, -1.0f, 0.78f);
            f.Item("pickup", "Medkit", "c_med2", "medkit", "Аптечка", 4, 1, -0.4f, -1.0f, 0.78f, 20f);
            return f;
        }

        public static FloorPlan House(int n)
        {
            var f = new FloorPlan { W = 3, H = 3 };
            f.Room("house", n == 0 ? 2 : 0, "Wood", "Wood", "Plaster", R(0, 0, 3, 3));
            f.Door(1, 0, false, "h_" + n);
            f.Prop("Bed", 0, 2, 'W', 0.3f); f.Prop("Table", 2, 1, 'E'); f.Prop("Chair", 1, 1, 'C', 0.5f, 0.2f, 60f * n); f.Prop(n == 1 ? "Shelf" : "Cabinet", 1, 2, 'N'); f.Prop("Wardrobe", 2, 2, 'N', 0.3f); f.Prop("Radiator", 0, 0, 'W');
            if (n == 0)
            {
                var d = f.Item("note", "Note", "h_doc", "", "Письмо санитара", 2, 1, 1.0f, 0.3f, 0.78f, 90f); d.document = true;
                d.text = "Мама, я не могу отсюда уехать.\n\nНам платят за каждого нового. Мы пишем им письма: «пропал пациент, найдите». Приезжают хорошие люди, те, кто не может пройти мимо.\n\nСледующий номер шестьдесят семь. Я сам опустил письмо в ящик. Прости меня.";
            }
            f.Item("pickup", n == 1 ? "Medkit" : "Battery", "h_it" + n, n == 1 ? "medkit" : "battery", n == 1 ? "Аптечка" : "Батарейки", 2, 1, 1.0f, -0.5f, 0.78f, 30f);
            return f;
        }
    }
}
