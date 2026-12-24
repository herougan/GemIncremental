using System.Collections.Generic;
using TowerDefence.Stages;

namespace GemTD
{
	/// <summary>
	/// The twelve zones and their hand-made maps, two each, taking turns by stage. Every map is 16 x 12:
	/// '.' path, '#' wall, 'B' gem plot, 'S' where enemies come in, 'D' the Core (see MapGenerator.LoadMap).
	/// The first row is the edge nearest the camera.
	///
	/// What makes one work: fields 3 to 5 tiles wide, plots that watch the path twice next to plots that
	/// barely see it, and at least one gap that a rock or two can close to send everyone the long way round.
	/// BoardMapTest measures all of that, so edit freely and run it.
	/// </summary>
	public static partial class ZoneLibrary
	{
		static partial void AddRows(List<ZoneDef> rows)
		{
			rows.Add(new ZoneDef
			{
				Index = 0, Id = "forest", Name = "Mystic Forest", Biome = StageType.Forest,
				Blurb = "Mossy ruins under old trees. The way in is wide, the way round is long.",
				Maps = new[]
				{
					// A ruined wall with one gap in it: stop the gap and the walk nearly doubles.
					Rows(
						"################",
						"#BB#BBB#BBB#BBB#",
						"#S.............#",
						"#..............#",
						"#..............#",
						"#BBBBBBB..BB...#",
						"#BBB#BBB..BB...#",
						"#..............#",
						"#..............#",
						"#D.............#",
						"#BB#BBB#BBB#BBB#",
						"################"),
					// A thicket. Many ways through, none of them straight.
					Rows(
						"################",
						"##BBB#....BBB###",
						"#BB......BB..BB#",
						"#S...BB......BB#",
						"#....BB..#.....#",
						"##..#....BB....#",
						"#BB.....BBB..#.#",
						"#BBB..#..BB....#",
						"#BB....B.....BB#",
						"##....BBB....BB#",
						"###BB..BB...D###",
						"################"),
				},
			});

			rows.Add(new ZoneDef
			{
				Index = 1, Id = "orchard", Name = "Orchard Uprising", Biome = StageType.Orchard,
				Blurb = "Neat rows of fruit trees, and everything in them is cross.",
				Maps = new[]
				{
					// Long rows with a way round either end.
					Rows(
						"################",
						"#S...BBB...BBB##",
						"#....BBB...BBB##",
						"#..B.....B.....#",
						"#..B..B..B..B..#",
						"#..B..B..B..B..#",
						"#..B..B..B..B..#",
						"#..B..B..B..B..#",
						"#.....B.....B..#",
						"##BBB...BBB....#",
						"##BBB...BBB...D#",
						"################"),
					// Three wide lawns joined by two gates.
					Rows(
						"################",
						"#BBBB#BBBB#BB###",
						"#S..........BB##",
						"#............BB#",
						"#BBB..BBBBB...B#",
						"#BBB..BBBBB....#",
						"#..............#",
						"#B...BBBBB..BBB#",
						"#BB..BBBBB..BB##",
						"#B.............#",
						"##BB..........D#",
						"################"),
				},
			});

			rows.Add(new ZoneDef
			{
				Index = 2, Id = "desert", Name = "Sunken Desert", Biome = StageType.Desert,
				Blurb = "Dunes wrapped round tombs that should have stayed shut.",
				Maps = new[]
				{
					// One great tomb in open sand.
					Rows(
						"################",
						"#S...BBBBB..BB##",
						"#....BBBB....BB#",
						"#.............B#",
						"#....#####.....#",
						"#BB..#BBB#..BB.#",
						"#BB..#BBB#..BB.#",
						"#....#####.....#",
						"#B.............#",
						"#BB....BBBB....#",
						"##BB..BBBBB...D#",
						"################"),
					// Two pyramids with a pass between them.
					Rows(
						"################",
						"#BBB#BBBB#S.BBB#",
						"#B.....B......B#",
						"#...##....##...#",
						"#..#BB#..#BB#..#",
						"#..BBBB..BBBB..#",
						"#..............#",
						"#B....#BB#....B#",
						"#BB..BBBBBB..BB#",
						"#B............B#",
						"#D....BBBB....##",
						"################"),
				},
			});

			rows.Add(new ZoneDef
			{
				Index = 3, Id = "hive", Name = "The Hive", Biome = StageType.Hive,
				Blurb = "Round wax chambers, each opening on the next.",
				Maps = new[]
				{
					// Two galleries joined by three round doors.
					Rows(
						"################",
						"##BB..BB...BBB##",
						"#BB....B....BB##",
						"#S...........BB#",
						"#.....BBB.....B#",
						"#BB..BBBBB..BBB#",
						"#BB...BBB...BB##",
						"#B...........B##",
						"#......B.......#",
						"#BB...BBB.....D#",
						"##BB.BBBBB..BB##",
						"################"),
					// Loose cells: every wall has a way past.
					Rows(
						"################",
						"##B...BB...BB###",
						"#B.....B....BB##",
						"#.....#.......B#",
						"#S...BBB...B...#",
						"#B....#...BBB..#",
						"##BB.....BB#...#",
						"#BBB...BBB....B#",
						"#B...#..B....BB#",
						"#...BBB....#...#",
						"#....B....BBB.D#",
						"################"),
				},
			});

			rows.Add(new ZoneDef
			{
				Index = 4, Id = "ocean", Name = "Atlantic Deep", Biome = StageType.Ocean,
				Blurb = "Currents bring them in from two sides at once.",
				Maps = new[]
				{
					// Two currents meet above the Core.
					Rows(
						"################",
						"#S....BBBB....S#",
						"#.....#BB#.....#",
						"#..B........B..#",
						"#.BBB..BB..BBB.#",
						"#..B..B##B..B..#",
						"#.....B##B.....#",
						"#BB....BB....BB#",
						"#BBB........BBB#",
						"#BB..BB..BB..BB#",
						"##...#BB.D#...##",
						"################"),
					// Both currents come from the west, round a wreck.
					Rows(
						"################",
						"###BBBB#BBBB####",
						"#S....BB.....BB#",
						"#.............B#",
						"#BB...##BB.....#",
						"#BBB.###BBB..B.#",
						"#BBB.###BBB..B.#",
						"#BB...##BB.....#",
						"#.............B#",
						"#S....BB.....BB#",
						"###BBBB#BB...D##",
						"################"),
				},
			});

			rows.Add(new ZoneDef
			{
				Index = 5, Id = "marble", Name = "Marble and Gold", Biome = StageType.Marble,
				Blurb = "Tall halls, long echoes and nowhere to hide.",
				Maps = new[]
				{
					// Two halls joined by three colonnades.
					Rows(
						"################",
						"#S...#BBBB#...B#",
						"#....BBBBBB....#",
						"#..............#",
						"#BB..B.BB.B..BB#",
						"#BB..B.BB.B..BB#",
						"#BB..B.BB.B..BB#",
						"#BB..B.BB.B..BB#",
						"#..............#",
						"#....BBBBBB....#",
						"#B...#BBBB#...D#",
						"################"),
					// Mirrored courts.
					Rows(
						"################",
						"#S....#BB#....B#",
						"#..B......B...B#",
						"#..B......B...B#",
						"#..BBB##BBB....#",
						"#..............#",
						"#..............#",
						"#....BBB##BBB..#",
						"#B...B......B..#",
						"#B...B......B..#",
						"#B....#BB#....D#",
						"################"),
				},
			});

			rows.Add(new ZoneDef
			{
				Index = 6, Id = "ice", Name = "Frozen Reach", Biome = StageType.Ice,
				Blurb = "A frozen lake you can only walk around.",
				Maps = new[]
				{
					// Either side of the glacier will do.
					Rows(
						"################",
						"#BBBB#S...BBBBB#",
						"#BB..........BB#",
						"#B............B#",
						"#...BBB##BBB...#",
						"#...BB####BB...#",
						"#...BB####BB...#",
						"#...BBB##BBB...#",
						"#B............B#",
						"#BB..........BB#",
						"#BBBBB..D.#BBBB#",
						"################"),
					// The lake lies between the gate and the Core.
					Rows(
						"################",
						"##BBB......BBBB#",
						"#BB....##....BB#",
						"#B....BBBB....B#",
						"#S...BB##BB....#",
						"#....B####B....#",
						"#....B####B....#",
						"#....BB##BB...D#",
						"#B....BBBB....B#",
						"#BB....##....BB#",
						"##BBB......BBBB#",
						"################"),
				},
			});

			rows.Add(new ZoneDef
			{
				Index = 7, Id = "haunted", Name = "The Haunted Attic", Biome = StageType.Haunted,
				Blurb = "Small rooms, odd doors, bad manners.",
				Maps = new[]
				{
					// Rooms full of doors.
					Rows(
						"################",
						"#S....#....BB..#",
						"#..BB.#.BB.....#",
						"#..BB...BB..#..#",
						"#.....#.....#..#",
						"#BB...#BB.B##..#",
						"###.###BB.BBB..#",
						"#B.....BB.....B#",
						"#B...B......#..#",
						"#..BB#..BB..#..#",
						"#......#BB....D#",
						"################"),
					// Trunks and boxes left in crooked aisles.
					Rows(
						"################",
						"#BBB..S#BBB...B#",
						"#BB....#BB....B#",
						"#B....BB......##",
						"#....BB......BB#",
						"##.#BB...BB..BB#",
						"#...B...BBB...B#",
						"#......BB#.....#",
						"#B.........#...#",
						"#BB....BBB.....#",
						"#BBB#..BBBB...D#",
						"################"),
				},
			});

			rows.Add(new ZoneDef
			{
				Index = 8, Id = "security", Name = "Security Zone", Biome = StageType.Security,
				Blurb = "Two gates, one vault, and every checkpoint is yours to close.",
				Maps = new[]
				{
					// Two guarded ramps and a shared yard.
					Rows(
						"################",
						"#S....BBBB....S#",
						"#.....#BB#.....#",
						"#..#........#..#",
						"#..#BB.##.BB#..#",
						"#..BBB.BB.BBB..#",
						"#..BB..BB..BB..#",
						"#..#...##...#..#",
						"#......BB......#",
						"#B....BBBB....B#",
						"#BB#...D...#BBB#",
						"################"),
					// The vault sits in the middle with one door.
					Rows(
						"################",
						"#S...........BB#",
						"#............BB#",
						"#..##BBBBB#....#",
						"#..#BB...BB#...#",
						"#..BB..D..BB...#",
						"#..BB.....BB...#",
						"#..#BB...BB#...#",
						"#..#####.###...#",
						"#..............#",
						"#BB...........B#",
						"################"),
				},
			});

			rows.Add(new ZoneDef
			{
				Index = 9, Id = "techno", Name = "Mad Laboratory", Biome = StageType.Techno,
				Blurb = "Conveyors, coils and things that hum.",
				Maps = new[]
				{
					// Benches with aisles between them.
					Rows(
						"################",
						"#S..BBBB....BBB#",
						"#...BBBB....BBB#",
						"#...####.##....#",
						"#........BB....#",
						"#BB.##...BB..BB#",
						"#BB.##......BBB#",
						"#....BB.....BBB#",
						"#....BB##.##...#",
						"#BBB...........#",
						"#BBBB....BBB..D#",
						"################"),
					// A belt that can be made to run twice as far.
					Rows(
						"################",
						"#S.....BB.....B#",
						"#......BB......#",
						"#BBB#..##..#...#",
						"#BBB#..BB..#BB.#",
						"#......BB..#BB.#",
						"#..........#...#",
						"#..#BB..#......#",
						"#..#BB..#BBB#..#",
						"#.......#BBB#..#",
						"#B......BB....D#",
						"################"),
				},
			});

			rows.Add(new ZoneDef
			{
				Index = 10, Id = "false_beings", Name = "False Beings", Biome = StageType.FalseBeings,
				Blurb = "An unfinished place, drawn by someone who had never seen one.",
				Maps = new[]
				{
					// A shape that leans.
					Rows(
						"################",
						"##BB....BBB..###",
						"#BB......B....B#",
						"#S...BB........#",
						"#...BBBB...BB..#",
						"#B...BB...BBB..#",
						"#BB......BBB...#",
						"#BBB.....BB...B#",
						"#BB...B......BB#",
						"#B...BBB...BBBB#",
						"##..BBBB.....D##",
						"################"),
					// A shape that leans the other way.
					Rows(
						"################",
						"###BB...BB.....#",
						"#BB....BBBB....#",
						"#B...B...BB...B#",
						"#S..BBB.......B#",
						"#...BB....B..BB#",
						"#B......BBBB..B#",
						"#BB..B..#BB....#",
						"###..BB....B...#",
						"#B...BBB...B..B#",
						"#BB....BB....D##",
						"################"),
				},
			});

			rows.Add(new ZoneDef
			{
				Index = 11, Id = "hell", Name = "The Last Fire", Biome = StageType.Hell,
				Blurb = "Basalt bridges over the last of the fire.",
				Maps = new[]
				{
					// Two gates open on one bridge.
					Rows(
						"################",
						"#S...###BB###BB#",
						"#.....BBB#....B#",
						"#..B..BB.......#",
						"#..B........B..#",
						"##BB..##BB..B..#",
						"##BB..##BB..B..#",
						"#..B........B..#",
						"#..B..BB.......#",
						"#.....BBB#....B#",
						"#S...###BB##.D##",
						"################"),
					// Down either side of the crater.
					Rows(
						"################",
						"#BB....S....BBB#",
						"#B............B#",
						"#...BB###BB....#",
						"#..BB#####BB...#",
						"#..B##BBB##B...#",
						"#....BBBBB.....#",
						"#....#BBB#.....#",
						"#..B.......B...#",
						"#..BBB...BBB...#",
						"#BB....D...BBBB#",
						"################"),
				},
			});
		}

		static string Rows(params string[] rows) => string.Join("\n", rows);
	}
}
