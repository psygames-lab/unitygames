using System;

// Integer lanes. A world unit contains 60 substeps, simulation runs at 60 Hz.
public sealed class Dive
{
    public const int W = 21, H = 11, Unit = 60, Cooldown = 480;
    public static readonly int[] DX = {0, 1, 0, -1, 0}, DY = {0, 0, 1, 0, -1};
    static readonly string[][] Reefs = {
        new[] {
            "*...................*",
            ".###.####.#.####.###.",
            ".....#....#....#.....",
            ".###.#.#.....#.#.###.",
            "...#...###.###...#...",
            ".....#.........#.....",
            ".###.#.##...##.#.###.",
            "...#......#......#...",
            ".#...###.###.###...#.",
            ".###.............###.",
            "*...................*"
        },
        new[] {
            "*.........#.........*",
            ".##.####..#..####.##.",
            "....#...........#....",
            ".##.#.##.###.##.#.##.",
            ".#.....#.....#.....#.",
            "...###...#.#...###...",
            ".#.....#.....#.....#.",
            ".##.##.#.###.#.##.##.",
            ".....................",
            ".###.###.....###.###.",
            "*........###........*"
        }
    };

    public sealed class Swimmer
    {
        public int x, y, dir, stun;
        public bool Centered => x % Unit == 0 && y % Unit == 0;
        public int Col => (x + 30) / Unit;
        public int Row => (y + 30) / Unit;
        public Swimmer(int c, int r) { x = c * Unit; y = r * Unit; }
        public int[] Pack() => new[] {x, y, dir, stun};
    }

    public Swimmer Pilot;
    public readonly Swimmer[] Hunters = new Swimmer[3];
    public readonly char[] Cells = new char[W * H];
    public int Lives = 3, Score, Left, Reef, Shield, Pulse, Grace, Age, Wanted;
    public bool Done => Lives == 0 || (Left == 0 && Reef == Reefs.Length - 1);
    public bool Next => Left == 0 && !Done;
    public Action<string,int> Event;

    public Dive() { Load(0); }

    public void Load(int level)
    {
        Reef = level;
        Left = 0;
        for (int i = 0; i < Cells.Length; ++i)
        {
            Cells[i] = i == 5*W+10 ? ' ' : Reefs[Reef][i/W][i%W];
            if (Cells[i] == '.' || Cells[i] == '*') Left++;
        }
        ResetCrew();
    }

    static Swimmer Spawn(int i) => i == 0 ? new Swimmer(3,2) :
                                   i == 1 ? new Swimmer(17,2) : new Swimmer(14,8);
    void ResetCrew()
    {
        Pilot = new Swimmer(10,5);
        for (int i = 0; i < Hunters.Length; i++) Hunters[i] = Spawn(i);
        Age = Wanted = Shield = Pulse = 0;
        Grace = 120;
    }

    public bool Open(int x, int y) => x >= 0 && x < W && y >= 0 && y < H && Cells[y*W+x] != '#';
    bool Can(Swimmer s, int d) => d != 0 && Open(s.Col+DX[d], s.Row+DY[d]);
    static int Opposite(int d) => d == 0 ? 0 : (d+1)%4+1;

    void Swim(Swimmer s, int speed)
    {
        // Never skip a junction even after a reversal halfway along a lane.
        for (int k = 0; k < speed && s.dir != 0; k++)
        {
            s.x += DX[s.dir];
            s.y += DY[s.dir];
            if (s.Centered) break;
        }
    }

    int Hunt(Swimmer h, int i)
    {
        int tx = Pilot.Col, ty = Pilot.Row;
        if (i == 1) { tx += DX[Pilot.dir]*3; ty += DY[Pilot.dir]*3; }
        if ((Age/60 + 3*i) % 14 < 4 || (i == 2 && Distance(h) < 9*Unit*Unit))
        {
            tx = i == 0 ? 0 : 20;
            ty = i == 1 ? 0 : 10;
        }
        int best = int.MaxValue, choice = 0;
        for (int d = 1; d <= 4; d++)
        {
            if (!Can(h,d) || d == Opposite(h.dir)) continue;
            int x = h.Col+DX[d]-tx, y = h.Row+DY[d]-ty;
            int cost = (x*x+y*y) * (Shield > 0 ? -1 : 1);
            if (cost < best) { best = cost; choice = d; }
        }
        return choice == 0 ? Opposite(h.dir) : choice;
    }

    int Distance(Swimmer h)
    {
        int x = h.x-Pilot.x, y = h.y-Pilot.y;
        return x*x+y*y;
    }

    public void Step(int direction, bool ping)
    {
        if (Done) return;
        if (Next) Load(Reef+1);
        if (Age==0 && direction==0 && !ping) return;
        Age++;
        if (Shield > 0) Shield--;
        if (Pulse > 0) Pulse--;
        if (Grace > 0) Grace--;
        if (direction != 0) Wanted = direction;
        if (ping && Pulse == 0)
        {
            Pulse = Cooldown;
            int hits = 0;
            foreach (var h in Hunters)
                if (Distance(h) <= 25*Unit*Unit) { h.stun = 145; hits++; }
            Event?.Invoke("sonar", hits);
        }
        if (Wanted != 0 && (Wanted == Opposite(Pilot.dir) || (Pilot.Centered && Can(Pilot,Wanted))))
        {
            Pilot.dir = Wanted;
            Wanted = 0;
        }
        if (Pilot.Centered && !Can(Pilot,Pilot.dir)) Pilot.dir = 0;
        Swim(Pilot,5);
        if (Pilot.Centered)
        {
            int idx = Pilot.Row*W+Pilot.Col;
            char treasure = Cells[idx];
            if (treasure == '.' || treasure == '*')
            {
                Cells[idx] = ' ';
                Left--;
                if (treasure == '*') Shield = 360;
                Score += treasure == '*' ? 100 : Shield > 0 ? 20 : 10;
                Event?.Invoke(treasure == '*' ? "star" : "pearl",idx);
                if (Left == 0) { Event?.Invoke("reef_clear",Reef+1); return; }
            }
        }
        for (int i = 0; i < Hunters.Length; i++)
        {
            var h = Hunters[i];
            if (h.stun > 0) { h.stun--; continue; }
            if (h.Centered) h.dir = Hunt(h,i);
            Swim(h,3+Reef);
            if (Distance(h) > 40*40 || Grace > 0) continue;
            if (Shield > 0)
            {
                Score += 200;
                Hunters[i] = Spawn(i);
                Hunters[i].stun = 120;
                Event?.Invoke("disarmed",i);
            }
            else
            {
                Lives--;
                Event?.Invoke("collision",i);
                if (Lives > 0) ResetCrew();
                return;
            }
        }
    }

    public object State() => new {
        reef = Reef, lives = Lives, score = Score, left = Left, age = Age, wanted = Wanted,
        shield = Shield, pulse = Pulse, grace = Grace, tiles = new string(Cells),
        sub = Pilot.Pack(), hunters = Array.ConvertAll(Hunters, h => h.Pack())
    };
}
