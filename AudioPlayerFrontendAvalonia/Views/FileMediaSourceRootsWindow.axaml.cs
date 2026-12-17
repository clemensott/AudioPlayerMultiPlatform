using System.Collections.Generic;
using System.Linq;
using AudioPlayerBackend.AudioLibrary.LibraryRepo;
using AudioPlayerBackend.AudioLibrary.PlaylistRepo;
using AudioPlayerBackend.AudioLibrary.PlaylistRepo.MediaSource;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace AudioPlayerFrontendAvalonia.Views;

public partial class FileMediaSourceRootsWindow : Window
{
    public FileMediaSourceRootsWindow()
    {
        InitializeComponent();
    }

    public FileMediaSourceRootsWindow(IEnumerable<FileMediaSourceRootWithPlaylists> roots, IPlaylistsRepo playlistsRepo)
        : this()
    {
        foreach (FileMediaSourceRootWithPlaylists root in roots)
        {
            splContent.Children.Add(CreateRootControl(root, playlistsRepo));
        }
    }

    private Control CreateRootControl(FileMediaSourceRootWithPlaylists root, IPlaylistsRepo playlistsRepo)
    {
        Grid container = new Grid()
        {
            Margin = new Thickness(3),
            ColumnDefinitions = new ColumnDefinitions("*,auto"),
            RowDefinitions = new RowDefinitions("auto,auto,auto,auto"),
        };

        TextBlock tblName = new TextBlock()
        {
            Text = root.Name,
            Margin = new Thickness(3),
            FontWeight = FontWeight.Bold,
        };
        container.Children.Add(tblName);

        TextBlock tblPath = new TextBlock()
        {
            Text = $"Path: {root.Path}",
            Margin = new Thickness(5, 2),
        };
        tblPath.SetValue(Grid.RowProperty, 1);
        container.Children.Add(tblPath);

        TextBlock tblUpdate = new TextBlock()
        {
            Text = $"Update: {FormatUpdateType(root.UpdateType)}",
            Margin = new Thickness(5, 2),
        };
        tblUpdate.SetValue(Grid.RowProperty, 2);
        container.Children.Add(tblUpdate);

        StackPanel splPlaylists = new StackPanel()
        {
            Margin = new Thickness(3),
        };
        splPlaylists.SetValue(Grid.RowProperty, 3);

        foreach (PlaylistInfo playlist in root.Playlists)
        {
            TextBlock tblPlaylist = new TextBlock()
            {
                Text = $"- {playlist.Name} (Songs: {playlist.SongsCount})",
                Margin = new Thickness(2),
            };
            splPlaylists.Children.Add(tblPlaylist);
        }

        container.Children.Add(splPlaylists);

        Button btnDelete = new Button()
        {
            Content = "x",
            Padding = new Thickness(8,3),
            Margin = new Thickness(5),
        };
        btnDelete.SetValue(Grid.ColumnProperty, 3);
        btnDelete.SetValue(Grid.RowProperty, 0);
        btnDelete.SetValue(Grid.RowSpanProperty, 3);
        btnDelete.Click += async (_, _) =>
        {
            foreach (PlaylistInfo playlist in root.Playlists)
            {
                await playlistsRepo.RemovePlaylist(playlist.Id);
            }

            container.IsVisible = false;
        };
        container.Children.Add(btnDelete);

        return container;
    }

    private static string FormatUpdateType(FileMediaSourceRootUpdateType updateType)
    {
        FileMediaSourceRootUpdateType[] values =
        [
            FileMediaSourceRootUpdateType.Folders,
            FileMediaSourceRootUpdateType.Songs
        ];

        return string.Join(" & ", values.Where(v => updateType.HasFlag(v)));
    }

    private void BtnClose_OnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}