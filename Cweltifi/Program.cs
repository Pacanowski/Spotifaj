

using NAudio.Dsp;
using NAudio.Wave;
using System.Numerics;
using System.Security.Cryptography;
namespace Cweltifi
{
    public class Song
    {
        public string Author;
        public string Name;
        public string FilePath;

        public int Length;

        public Song(string author, string name, int length, string filePath)
        {
            Author = author;
            Name = name;
            Length = length;
            FilePath = filePath;
        }
    }

    internal class Program
    {
        static Song current;
        static int progress = 0;

        static bool playing = false;

        static Task clock;

        static List<Song> songs = new List<Song>();
        static List<Song> validSongs = new List<Song>();
        static List<string> authors = new List<string>();

        static List<int> queue = new List<int>();

        static int order = 0;

        static bool shouldDisplay = true;

        static AudioFileReader file;
        static WasapiPlayer output = new WasapiPlayerBuilder().Build();

        static string PATH = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic) + "\\Spotifaj\\songs\\";
        static string PLAYLIST_PATH = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic) + "\\Spotifaj\\playlists\\";

        static bool loop = false;
        static bool shuffle = false;

        static int currentStrona = 0;
        static int maxSongsPerPage = 25;

        static bool playlist = false;
        static string TimeFromSeconds(int seconds)
        {
            int minutes = seconds / 60;
            int remainingSeconds = seconds % 60;
            string sekundy = remainingSeconds.ToString("D2");
            return $"{minutes}:"+sekundy;
        }
        static void ListSongs(int st, string? author = null)
        {
            int maxPages = 0;
            maxPages = (int)Math.Ceiling((double)queue.Count / maxSongsPerPage);

            if (st >= maxPages) {
                currentStrona--;
                return;
            }
           
            Console.Clear();
            shouldDisplay = false;
            int number = 0;
            List<Song> songsToDisplay = new List<Song>();
            validSongs.Clear();

            foreach (int i in queue)
            {
                validSongs.Add(songs[i]);
            }


            if (author != null && !playlist)
            {
                List<Song> songsByAuthor = new List<Song>();

                foreach (Song song in songs)
                {
                    if (song.Author.ToLower() == author.ToLower())
                    {
                        songsByAuthor.Add(song);
                    }
                }

                validSongs = songsByAuthor;
            }


            
            
            int n = songs.Count;
            bool multiplePages = validSongs.Count > maxSongsPerPage;



            if (multiplePages)
            {
                for (int i = 0; i < maxSongsPerPage; i++)
                {
                    int index = st * maxSongsPerPage + i;
                    if (index >= validSongs.Count) break;
                    songsToDisplay.Add(validSongs[index]);
                }
            }
            else
            {
                for (int i = 0; i < validSongs.Count; i++)
                {
                    songsToDisplay.Add(validSongs[i]);
                }
            }
            

            foreach (Song song in songsToDisplay)
            {
                Console.WriteLine($"{number}) {song.Name} - {song.Author}");
                number++;
            }
            if(multiplePages) Console.WriteLine($"Strona {st + 1}/{maxPages}");

            Console.SetCursorPosition(0, songsToDisplay.Count + 1);

            songsToDisplay.Clear();
        }

        static int getRandomSong(int currentID)
        {
            int n = currentID % songs.Count;
            Random random = new Random();
            int rand = random.Next(songs.Count);
            if(rand == n) return getRandomSong(currentID);
            return rand;
        }

        static int FindOrder()
        {
            string n = current.FilePath;

            for (int i = 0; i < queue.Count; i++)
            {
                if (songs[queue[i]].FilePath == current.FilePath) return i;

            }
            return 0;
        }

        static bool PlaySongByTitle(string title)
        {

            if(title.Length < 2) return false;

            int id = 0;
            title = title.ToLower();
            foreach (Song song in songs) { 
                string name = song.Name.ToLower();
                

                if (name == title)
                {
                    SetSong(song);
                    order = id;
                    return true;
                }
                else 

                if (name.Contains(title))
                {
                    SetSong(song);
                    order = id;
                    return true;
                } else

                if (title.Length > 3)
                { 
                     string shortTitle = title.Substring(0, 3);
                        if(name.StartsWith(shortTitle))
                        {
                            SetSong(song);
                                order = id;
                            return true;
                        }

                }else 
                id++;
            }
            return false;
        }

        static void PlayNextSong()
        {

            if (loop)
            {
                SetSong(current);
            }
            else if (shuffle)
            {
                order++;
                SetSong(songs[getRandomSong(order)]);
            }
            else
            {
                order = (order + 1) % queue.Count;
                SetSong(songs[queue[order]]);
            }
        }

        static void AddSong(string author, string name, int length, string filePath)
        {
            Song newsong = new Song(author, name, length, filePath);
            songs.Add(newsong);
        }

        static void EmptyLine()
        {
            Console.WriteLine(" ");
        }

        static void LongLine()
        {
            Console.WriteLine("=======================");
        }

        static void Display()
        {
            Console.Clear();

            static async Task Clock()
            {

                while (true)
                {
                    if (shouldDisplay)
                    {

                        Console.SetCursorPosition(0, 0);

                        Console.WriteLine("==== Spotifaj ====");
                        EmptyLine();
                        Console.WriteLine($"  | {current.Name}");
                        Console.WriteLine($"  | {current.Author}");
                        EmptyLine();
                        Console.WriteLine($" {TimeFromSeconds(progress)} / {TimeFromSeconds(current.Length)}");
                        EmptyLine();
                        Console.WriteLine($" Loop : {loop}");
                        Console.WriteLine($" Shuffle : {shuffle}");
                        EmptyLine();
                        LongLine();
                        Console.WriteLine("wpisz komende: ");

                        if (playing && progress < current.Length) progress++;
                        if(progress == current.Length)
                        {
                            progress = 0;
                            PlayNextSong();
                        }

                        await Task.Delay(1000);
                    }
                }
            }
            clock = Clock();
        }

        static void SetEmptySong()
        {
            Song empty = new Song("Not playing", "Not playing", 0, "");
            current = empty;
        }

        static void SetSong(Song song)
        {

            Console.Clear();

            output?.Stop();
            output?.Dispose();
            output = null;

            file?.Dispose();
            file = null;

            current.Name = song.Name;
            current.Author = song.Author;
            current.FilePath = song.FilePath;

            string newPath = song.FilePath;

            file = new AudioFileReader(newPath);
            
            current.Length = file.TotalTime.Seconds + file.TotalTime.Minutes * 60;

            output = new WasapiPlayerBuilder().Build();
            output.Init(file);
            output.Play();

            playing = true;
            progress = 0;
        }

        static void SetSong(int n)
        {
            if (n > validSongs.Count || n < 0) return;
            SetSong(validSongs[n]);
        }
        

        static void HandleCommands(string command)
        {
            Console.Clear();

            if (PlaySongByTitle(command)) return;

            if (command.StartsWith("load") && command.Length > 5)
            {
                string playlistName = command.Substring(5).Trim();
                LoadPlaylist(playlistName);
            }

            switch (command)
            {
                case "play":
                    output?.Play();
                    playing = true;
                    break;

                case "unload":
                   ResetQueue();
                   break;

                case "pause":
                    output?.Pause();
                    playing = false;
                    break;

                case "next":
                    PlayNextSong();
                    Console.WriteLine("Playing next song");
                    break;

                case "list":
                    currentStrona = 0;
                    ListSongs(currentStrona);
                    break;

                case "loop":
                    loop = !loop;
                    break;

                case "shuffle":
                    shuffle = !shuffle;
                    break;
                case "reset":
                    SetSong(songs[order]);
                    break;

            }
        }

        static void LoadFromFolder()
        {
            string[] files = Directory.GetFiles(PATH);
            List<string> rozszerzenia = new List<string> { ".mp3", ".wav", ".m4a"};
            foreach (string file in files)
            {
                string extension = Path.GetExtension(file);
                if(!rozszerzenia.Contains(extension)) continue;
                string name = Path.GetFileNameWithoutExtension(file);

                if(name.Contains("(Official Audio)"))
                {
                    int miejsce = name.IndexOf("(Official Audio)");
                    name = name.Substring(0, miejsce).Trim();
                }

                if (name.Contains("(Official Video)"))
                {
                    int miejsce = name.IndexOf("(Official Video)");
                    name = name.Substring(0, miejsce).Trim();
                }

                if (songs.Any(s => s.Name == name)) continue;
                List<char> seperators = new List<char> { '-', '–', '-' };
                int tries = 0;
                foreach (char sep in seperators)
                {
                    tries++;
                    if (name.Contains(sep))
                    {
                        int miejsce = name.IndexOf(sep);
                        string autor = name.Substring(0, miejsce).Trim();
                        name = name.Substring(miejsce + 1).Trim();
                        AddSong(autor, name, 0, file);
                        string aut = autor.ToLower();
                        if (!authors.Contains(aut)) authors.Add(aut);
                        break;
                    }
                    else
                    {
                        continue;
                    }
                    
                }
                if(tries == seperators.Count) AddSong("Unknown", name, 0, file);
            }
        }

        static void ResetQueue()
        {
            playlist = false;
            order = 0;
            queue.Clear();
            int id = 0;
            foreach(Song song in songs)
            {
                queue.Add(id);
                id++;
            }
            SetSong(songs[queue[order]]);
        }

        static void LoadPlaylist(string name)
        {
            
            string sciezka = PLAYLIST_PATH + name + ".txt";
            if (!File.Exists(sciezka)) return;
            string extension = Path.GetExtension(sciezka);
            if (!extension.Equals(".txt")) return;

            order = 0;
            queue.Clear();

            List<string> sQueue = new List<string>();

            sQueue = File.ReadAllLines(sciezka).ToList();

            foreach(string s in sQueue)
            {
                int id = 0;
                foreach(Song song in songs)
                {

                    if(song.Name == s)
                    {
                        queue.Add(id);
                    }
                    else
                    {
                        id++;
                    } 

                }
            }
            playlist = true;
            SetSong(songs[queue[order]]);

        }

        static void RemoveFromPlaylist(string name, int songId)
        {
            string sciezka = PLAYLIST_PATH + name + ".txt";
            if (!File.Exists(sciezka)) return;
            string extension = Path.GetExtension(sciezka);
            if (!extension.Equals(".txt")) return;

            List<string> lines = new List<string>();
            lines = File.ReadAllLines(sciezka).ToList();

            List<string> nowa = new List<string>();

            foreach(string line in lines)
            {
                if (int.TryParse(line, out int number))
                {
                    if(number != songId) nowa.Add(line);
                }
            }

            File.WriteAllLines(sciezka, nowa);
        }

        static void RemoveLastSong(string name)
        {
            string sciezka = Path.Combine(PLAYLIST_PATH, name + ".txt");
            if (!File.Exists(sciezka)) return;

            string extension = Path.GetExtension(sciezka);
            if (!extension.Equals(".txt", StringComparison.OrdinalIgnoreCase)) return;

            List<string> lines = File.ReadAllLines(sciezka).ToList();
            if (lines.Count == 0) return;

            lines.RemoveAt(lines.Count - 1);
            File.WriteAllLines(sciezka, lines);
        }

        static void AddSongToPlaylist(string playlistName, string SongName)
        {
            string sciezka = Path.Combine(PLAYLIST_PATH, playlistName + ".txt");
            if (!File.Exists(sciezka))
            {
                Directory.CreateDirectory(PLAYLIST_PATH);
                File.WriteAllText(sciezka, " ");
            }

            string extension = Path.GetExtension(sciezka);
            if (!extension.Equals(".txt", StringComparison.OrdinalIgnoreCase)) return;

            List<string> lines = File.ReadAllLines(sciezka).ToList();
            if (lines.Count == 0) return;

            lines.Add(SongName);
            File.WriteAllLines(sciezka, lines);
        }

        static void RemovePlaylist(string name)
        {

            Console.WriteLine($"Czy na pewno chcesz usunac playlistę {name}? (Tak/Nie)");
            string wybor = Console.ReadLine().Trim().ToLower();

            if(wybor != "tak" && wybor != "t") return;


            string sciezka = Path.Combine(PLAYLIST_PATH, name + ".txt");
            if (!File.Exists(sciezka)) return;
            string extension = Path.GetExtension(sciezka);
            if (!extension.Equals(".txt")) return;
            File.Delete(sciezka);
        }

        static void HandleListCommands(string choice)
        {
            if (choice.StartsWith("remove") && choice.Length > 7)
            {
                string nameAndSong = choice.Substring(7).Trim();
                if (!nameAndSong.Contains(" ")) RemovePlaylist(nameAndSong);
                if (!nameAndSong.Contains(" ")) return;
                string name = nameAndSong.Split(' ')[0];
                string song = nameAndSong.Split(' ')[1];

                if (song == "last")
                {
                    RemoveLastSong(name);

                }
                else

                    if (int.TryParse(song, out int numb))
                    {
                        RemoveFromPlaylist(name, numb);
                    }
                    else
                    {
                        return;
                    }

            }
            else

                if (choice.StartsWith("add") && choice.Length > 4)
                {
                    string nameAndSong = choice.Substring(4).Trim();
                    if (!nameAndSong.Contains(" ")) return;

                    string name = nameAndSong.Split(' ')[0];
                    string song = nameAndSong.Split(' ')[1];

                    if (int.TryParse(song, out int numb))
                    {
                        if(numb >= songs.Count || numb < 0)
                        {
                            Console.WriteLine("Zly song id");
                            return;
                        }
                        numb = numb + currentStrona * maxSongsPerPage;
                        string nazwa = songs[numb].Name;
                        AddSongToPlaylist(name, nazwa);
                    }
                    else
                    {
                        return;
                    }

                }
                else

                    if (choice == "back")
                    {
                        Console.Clear();
                        shouldDisplay = true;
                    }
                    else

                        if (choice == "next")
                        {
                            currentStrona++;
                            ListSongs(currentStrona);
                        }
                        else

                            if (choice == "last")
                            {
                                if (currentStrona > 0)
                                {
                                    currentStrona--;
                                    ListSongs(currentStrona);
                                }

                            }
                            else

                                if (authors.Contains(choice.ToLower()))
                                {
                                    ListSongs(currentStrona, choice.ToLower());
                                }
                                else


                                    if (PlaySongByTitle(choice))
                                    {
                                        Console.Clear();
                                        shouldDisplay = true;
                                    }
                                    else


                                        if (int.TryParse(choice, out int number))
                                        {
                                            if (number >= songs.Count || number < 0)
                                            {
                                                Console.WriteLine("Zly song id");
                                            }
                                            else
                                            {
                                                SetSong(number + currentStrona * maxSongsPerPage);
                                                Console.Clear();
                                                shouldDisplay = true;
                                            }

                                        }
                                        else
                                        {
                                            Console.WriteLine("Zly song id");
                                        }
        }
    


        static void Main(string[] args)
        {
            Console.Title = "Spotifaj";
            SetEmptySong();
            LoadFromFolder();
            ResetQueue();
            

            if(songs.Count == 0)
                            {
                Console.WriteLine("Nie znaleziono zadnych piosenek w folderze: " + PATH);
                Console.WriteLine("Dodaj piosenki do tego folderu i uruchom program ponownie");
                Console.ReadKey();
                return;
            }

            SetSong(songs[0]);

            Display();

            while (true)
            {
                if (shouldDisplay)
                {
                    Console.SetCursorPosition(0, 13);

                    string choice = Console.ReadLine();

                    HandleCommands(choice);
                }

                if (!shouldDisplay)
                {



                    string choice = Console.ReadLine();
                    HandleListCommands(choice);

                }
            }
        }
    }
}
