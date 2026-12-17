using System;
using System.Collections.Generic;
using System.IO;

namespace AudioPlayerBackend.AudioLibrary.PlaylistRepo
{
    public struct Song : IEquatable<Song>
    {
        private const string separator = " - ";

        public Guid Id { get; set; }

        public int Index { get; set; }

        public string Title { get; set; }

        public string Artist { get; set; }

        public string FullPath { get; set; }

        public Song(string path)
        {
            Id = Guid.NewGuid();
            Index = -1;

            string fileName = Path.GetFileNameWithoutExtension(path);
            int separatorIndex = fileName.IndexOf(separator, StringComparison.OrdinalIgnoreCase);

            if (separatorIndex != -1)
            {
                Artist = fileName.Remove(separatorIndex);
                Title = fileName.Remove(0, separatorIndex + separator.Length);
            }
            else
            {
                Artist = null;
                Title = fileName;
            }

            FullPath = path;
        }

        public Song(string title, string artist, string fullPath)
        {
            Id = Guid.NewGuid();
            Index = -1;

            Title = title;
            Artist = artist;

            FullPath = fullPath;
        }

        public Song(Guid id, int index, string title, string artist, string fullPath) : this()
        {
            Id = id;
            Index = index;
            Title = title;
            Artist = artist;
            FullPath = fullPath;
        }

        public Song WithIndex(int index)
        {
            return new Song(Id, index, Title, Artist, FullPath);
        }

        public override bool Equals(object obj)
        {
            return obj is Song && Equals((Song)obj);
        }

        public bool Equals(Song other)
        {
            return Title == other.Title &&
                   Artist == other.Artist &&
                   FullPath == other.FullPath;
        }

        public override int GetHashCode()
        {
            var hashCode = -982487627;
            hashCode = hashCode * -1521134295 + EqualityComparer<string>.Default.GetHashCode(Title);
            hashCode = hashCode * -1521134295 + EqualityComparer<string>.Default.GetHashCode(Artist);
            hashCode = hashCode * -1521134295 + EqualityComparer<string>.Default.GetHashCode(FullPath);
            return hashCode;
        }

        public override string ToString()
        {
            return FullPath;
        }

        public static bool operator ==(Song song1, Song song2)
        {
            return song1.Equals(song2);
        }

        public static bool operator !=(Song song1, Song song2)
        {
            return !(song1 == song2);
        }
    }
}
