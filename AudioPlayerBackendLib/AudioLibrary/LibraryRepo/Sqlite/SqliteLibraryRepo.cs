using AudioPlayerBackend.AudioLibrary.Database.Sql;
using AudioPlayerBackend.AudioLibrary.Database.Sql.Extensions;
using AudioPlayerBackend.Player;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AudioPlayerBackend.AudioLibrary.LibraryRepo.Sqlite
{
    internal class SqliteLibraryRepo : BaseSqlRepo, ILibraryRepo
    {
        // play state should not be saved in db
        // because playback should not be resume on startup of service
        private PlaybackState playState;

        public event EventHandler<AudioLibraryChangeArgs<PlaybackState>> PlayStateChanged;
        public event EventHandler<AudioLibraryChangeArgs<double>> VolumeChanged;
        public event EventHandler<AudioLibraryChangeArgs<Guid?>> CurrentPlaylistIdChanged;
        public event EventHandler<AudioLibraryChangeArgs<DateTime?>> FoldersLastUpdatedChanged;

        public SqliteLibraryRepo(ISqlExecuteService sqlExecuteService) : base(sqlExecuteService)
        {
            playState = PlaybackState.Paused;
        }

        public override async Task Start()
        {
            // IMPORTANT: this sql must run after the init sql in playlists repo
            //            because this sql builds on the other
            const string sql = @"
                CREATE TABLE IF NOT EXISTS libraries
                (
                    id                   INTEGER PRIMARY KEY AUTOINCREMENT,
                    play_state           INTEGER NOT NULL,
                    volume               REAL    NOT NULL,
                    current_playlist_id  TEXT REFERENCES playlists (id),
                    folders_last_updated INTEGER,
                    created              TEXT    NOT NULL DEFAULT CURRENT_TIMESTAMP
                );

                INSERT INTO libraries (play_state, volume, current_playlist_id)
                SELECT 2, 1, null
                FROM (SELECT 1) as d
                WHERE NOT EXISTS(SELECT id FROM libraries);
            ";
            await sqlExecuteService.ExecuteNonQueryAsync(sql);
        }

        public async Task<Library> GetLibrary()
        {
            const string librarySql = @"
                SELECT play_state, volume, current_playlist_id, folders_last_updated
                FROM libraries
                LIMIT 1;
            ";

            (PlaybackState playState, double volume, Guid? currentPlaylistId, DateTime? foldersLastUpdated) lib = await sqlExecuteService.ExecuteReadFirstAsync(reader =>
            {
                //PlaybackState playState = (PlaybackState)reader.GetInt64("play_state");
                PlaybackState playState = this.playState;
                double volume = reader.GetDouble("volume");
                Guid? currentPlaylistId = reader.GetGuidNullableFromString("current_playlist_id");
                DateTime? foldersLastUpdated = reader.GetDateTimeNullableFromInt64("folders_last_updated");

                return (playState, volume, currentPlaylistId, foldersLastUpdated);
            }, librarySql);

            const string playlistsSql = @"
                SELECT id, type, name, songs_count, files_last_updated, songs_last_updated
                FROM playlists
                ORDER BY index_value;
            ";

            IList<PlaylistInfo> playlists = await sqlExecuteService.ExecuteReadAllAsync(reader =>
            {
                Guid id = reader.GetGuidFromString("id");
                PlaylistType type = (PlaylistType)reader.GetInt64("type");
                string name = reader.GetString("name");
                int songsCount = (int)reader.GetInt64("songs_count");
                DateTime? filesLastUpdated = reader.GetDateTimeNullableFromInt64("files_last_updated");
                DateTime? songsLastUpdated = reader.GetDateTimeNullableFromInt64("songs_last_updated");

                return new PlaylistInfo(id, type, name, songsCount, filesLastUpdated, songsLastUpdated);
            }, playlistsSql);

            return new Library(lib.playState, lib.volume, lib.currentPlaylistId, playlists, lib.foldersLastUpdated);
        }

        private Task UpdateLibraryValue(string columnName, object value)
        {
            string sql = $@"
                UPDATE libraries
                SET {columnName} = @value
                WHERE 1;
            ";
            KeyValuePair<string, object>[] parameters = CreateParams("value", value);

            return sqlExecuteService.ExecuteNonQueryAsync(sql, parameters);
        }

        public Task SetPlayState(PlaybackState playState)
        {
            //await UpdateLibraryValue("play_state", (long)playState);
            this.playState = playState;
            PlayStateChanged?.Invoke(this, new AudioLibraryChangeArgs<PlaybackState>(playState));

            return Task.CompletedTask;
        }

        public async Task SetVolume(double volume)
        {
            await UpdateLibraryValue("volume", volume);
            VolumeChanged?.Invoke(this, new AudioLibraryChangeArgs<double>(volume));
        }

        public async Task SetCurrentPlaylistId(Guid? currentPlaylistId)
        {
            await UpdateLibraryValue("current_playlist_id", currentPlaylistId?.ToString());
            CurrentPlaylistIdChanged?.Invoke(this, new AudioLibraryChangeArgs<Guid?>(currentPlaylistId));
        }

        public async Task SetFoldersLastUpdated(DateTime? foldersLastUpdated)
        {
            await UpdateLibraryValue("folders_last_updated", foldersLastUpdated?.Ticks);
            FoldersLastUpdatedChanged?.Invoke(this, new AudioLibraryChangeArgs<DateTime?>(foldersLastUpdated));
        }

        private async Task<Guid?> GetNextPlaylistId(Guid playlistId)
        {
            const string loadNextPlaylistIdSql = @"
                SELECT next_playlist_id
                FROM next_playlists
                WHERE playlist_id = @playlistId
                LIMIT 1;
            ";
            KeyValuePair<string, object>[] loadNextPlaylistIdParameters =
                CreateParams("playlistId", playlistId.ToString());
            string nextPlaylistIdText =
                await sqlExecuteService.ExecuteScalarAsync<string>(loadNextPlaylistIdSql, loadNextPlaylistIdParameters);
            if (nextPlaylistIdText != null)
            {
                return Guid.Parse(nextPlaylistIdText);
            }

            const string loadNextIndexPlaylistIdSql = @"
                SELECT src_playlist.id
                FROM playlists as src_playlist
                WHERE src_playlist.index_value in
                      (SELECT (index_playlist.index_value + 1) % (SELECT count(*) FROM playlists) as 'next_index_value'
                       FROM playlists as index_playlist
                       WHERE index_playlist.id = @playlistId)
                LIMIT 1;
            ";
            KeyValuePair<string, object>[] loadNextIndexPlaylistIdParameters =
                CreateParams("playlistId", playlistId.ToString());
            string nextIndexPlaylistIdText =
                await sqlExecuteService.ExecuteScalarAsync<string>(loadNextIndexPlaylistIdSql,
                    loadNextIndexPlaylistIdParameters);
            return nextIndexPlaylistIdText == null ? (Guid?)null : Guid.Parse(nextIndexPlaylistIdText);
        }

        public async Task SetNextPlaylistId(Guid playlistId, bool forceChangeOfPlaylist)
        {
            Guid? nextPlaylistId = await GetNextPlaylistId(playlistId);
            if (nextPlaylistId == playlistId)
            {
                if (!forceChangeOfPlaylist) return;
                nextPlaylistId = null;
            }

            const string updateCurrentPlaylistSql = @"
                UPDATE libraries
                SET current_playlist_id = @nextPlaylistId
                WHERE current_playlist_id = @playlistId;
            ";
            KeyValuePair<string, object>[] parameters = CreateParams("playlistId", playlistId.ToString(), "nextPlaylistId", nextPlaylistId?.ToString());

            int changedRows = await sqlExecuteService.ExecuteNonQueryAsync(updateCurrentPlaylistSql, parameters);
            if (changedRows > 0)
            {
                CurrentPlaylistIdChanged?.Invoke(this, new AudioLibraryChangeArgs<Guid?>(nextPlaylistId));
            }
        }
    }
}
