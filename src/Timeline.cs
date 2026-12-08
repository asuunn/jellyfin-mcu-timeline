using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Jellyfin.Plugin.McuTimeline;

public record Film(int Year, params string[] Titles);

public static class Timeline
{
    // In story order. Move lines around to change the order, then rebuild.
    public static readonly Film[] Films =
    {
        new(2011, "Captain America: The First Avenger"),
        new(2019, "Captain Marvel"),
        new(2008, "Iron Man"),
        new(2010, "Iron Man 2"),
        new(2011, "Thor"),
        new(2008, "The Incredible Hulk"),
        new(2012, "The Avengers", "Avengers Assemble", "Marvel's The Avengers"),
        new(2013, "Thor: The Dark World"),
        new(2013, "Iron Man 3", "Iron Man Three"),
        new(2014, "Captain America: The Winter Soldier"),
        new(2014, "Guardians of the Galaxy"),
        new(2017, "Guardians of the Galaxy Vol. 2"),
        new(2015, "Avengers: Age of Ultron"),
        new(2015, "Ant-Man"),
        new(2016, "Captain America: Civil War"),
        new(2021, "Black Widow"),
        new(2018, "Black Panther"),
        new(2017, "Spider-Man: Homecoming"),
        new(2016, "Doctor Strange"),
        new(2017, "Thor: Ragnarok"),
        new(2018, "Ant-Man and the Wasp"),
        new(2018, "Avengers: Infinity War"),
        new(2019, "Avengers: Endgame"),
        new(2021, "Shang-Chi and the Legend of the Ten Rings"),
        new(2019, "Spider-Man: Far From Home"),
        new(2021, "Eternals"),
        new(2021, "Spider-Man: No Way Home"),
        new(2022, "Doctor Strange in the Multiverse of Madness"),
        new(2022, "Black Panther: Wakanda Forever"),
        new(2022, "Thor: Love and Thunder"),
        new(2023, "Ant-Man and the Wasp: Quantumania"),
        new(2023, "Guardians of the Galaxy Vol. 3", "Guardians of the Galaxy Volume 3"),
        new(2023, "The Marvels"),
        new(2024, "Deadpool & Wolverine"),
        new(2025, "Captain America: Brave New World"),
        new(2025, "Thunderbolts*", "Thunderbolts* The New Avengers"),
        new(2026, "Spider-Man: Brand New Day"),
        new(2025, "The Fantastic Four: First Steps", "The Fantastic 4: First Steps"),
        new(2026, "Avengers: Doomsday"),
    };

    public static string Normalise(string? title)
    {
        var text = new StringBuilder();
        foreach (var c in (title ?? string.Empty).Replace("&", "and").ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c))
            {
                text.Append(c);
            }
        }

        return text.ToString();
    }

    public static bool Matches(Film film, string? name, string? originalTitle, int? year)
    {
        // Allow a year either side for regional release dates.
        if (year is null || Math.Abs(year.Value - film.Year) > 1)
        {
            return false;
        }

        var wanted = new HashSet<string>(film.Titles.Select(Normalise));
        return wanted.Contains(Normalise(name)) || wanted.Contains(Normalise(originalTitle));
    }
}
