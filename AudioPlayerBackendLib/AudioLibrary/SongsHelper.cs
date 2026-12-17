using AudioPlayerBackend.AudioLibrary.PlaylistRepo;
using StdOttStandard.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using StdOttStandard.TextSearch;

namespace AudioPlayerBackend.AudioLibrary
{
    static class SongsHelper
    {
        private static readonly Random ran = new Random();

        private static TextSearcher<Song> textSearcher = new TextSearcher<Song>(new string[]
        {
            " ", ",", "."
        }, s => new string[]
        {
            s.Title,
            s.Artist,
        })
        {
            MinPriority = 3
        };

        public static IEnumerable<Song> GetShuffledSongs(IEnumerable<IEnumerable<Song>> allSongs)
        {
            return allSongs.SelectMany(songs => songs).Distinct().OrderBy(s => ran.Next());
        }

        public static bool GetIsSearching(string searchKey)
        {
            return !string.IsNullOrEmpty(searchKey);
        }

        public static IEnumerable<Song> GetAllSongs(Playlist playlist)
        {
            return GetAllSongs(playlist.Songs, playlist.Shuffle);
        }

        public static IEnumerable<Song> GetAllSongs(IEnumerable<Song> allSongsShuffled, OrderType shuffle)
        {
            switch (shuffle)
            {
                case OrderType.ByTitleAndArtist:
                    return allSongsShuffled.OrderBy(s => s.Title).ThenBy(s => s.Artist);

                case OrderType.ByPath:
                    return allSongsShuffled.OrderBy(s => s.FullPath);

                case OrderType.Custom:
                    return allSongsShuffled;
            }

            throw new ArgumentException("Type is not implemented: " + shuffle, nameof(shuffle));
        }

        public static IEnumerable<Song> GetFilteredSongs(IEnumerable<Song> allSongs, string searchKey, Func<bool> isCanceled)
        {
            if (!GetIsSearching(searchKey)) return allSongs;

            return textSearcher.Search(allSongs, searchKey, isCanceled);
        }

        public static (Song? song, bool overflow) GetNextSong(IEnumerable<Song> allSongsShuffled, OrderType shuffle, Song? currentSong = null)
        {
            if (!currentSong.HasValue) return (null, false);

            (Song next, bool found, bool overflow) = GetAllSongs(allSongsShuffled, shuffle)
                .NextOrDefault(currentSong.Value);

            return (found ? (Song?)next : null, overflow);
        }

        public static (Song? song, bool overflow) GetNextSong(Playlist playlist, Song? currentSong = null)
        {
            if (!currentSong.HasValue) currentSong = playlist?.GetCurrentSong();
            return GetNextSong(playlist.Songs, playlist.Shuffle, currentSong);
        }

        public static (Song? song, bool underflow) GetPreviousSong(IEnumerable<Song> allSongsShuffled, OrderType shuffle, Song? currentSong)
        {
            if (!currentSong.HasValue) return (null, false);

            (Song previous, bool found, bool underflow) = GetAllSongs(allSongsShuffled, shuffle)
                .PreviousOrDefault(currentSong.Value);

            return (found ? (Song?)previous : null, underflow);
        }
    }
}
