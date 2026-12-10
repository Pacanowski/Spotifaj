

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

        static int order = 0;

        static bool shouldDisplay = true;

        static AudioFileReader file;
        static WasapiPlayer output = new WasapiPlayerBuilder().Build();

        static string PATH = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic) + "\\Spotifaj\\songs\\";

        static bool loop = false;
        static bool shuffle = false;

        static int currentStrona = 0;
        static int maxSongsPerPage = 25;
        static string TimeFromSeconds(int seconds)
        {
            int minutes = seconds / 60;
            int remainingSeconds = seconds % 60;
            string sekundy = remainingSeconds.ToString("D2");
            return $"{minutes}:"+sekundy;
        }
        static void ListSongs(int st)
        {
            int maxPages = (int)Math.Ceiling((double)songs.Count / maxSongsPerPage);
            if (st >= maxPages) {
                currentStrona--;
                return;
            }
           
            Console.Clear();
            shouldDisplay = false;
            int number = 0;

            List<Song> songsToDisplay = new List<Song>();
            int n = songs.Count;

            

            for (int i = 0; i < maxSongsPerPage; i++)
            {
                int index = st * maxSongsPerPage + i;
                if (index >= n) break;
                songsToDisplay.Add(songs[index]);
            }

            foreach (Song song in songsToDisplay)
            {
                Console.WriteLine($"{number}) {song.Name} - {song.Author}");
                number++;
            }
            Console.WriteLine($"Strona {st + 1}/{maxPages}");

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

        static void PlayNextSong()
        {

            if (loop)
            {
                SetSong(songs[order]);
            }
            else if (shuffle)
            {
                order++;
                SetSong(songs[getRandomSong(order)]);
            }
            else
            {
                order++;
                SetSong(songs[order % songs.Count]);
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
            static async Task Clock()
            {

                Console.Clear();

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
            if(n > songs.Count || n < 0) return;
            SetSong(songs[n]);
            order = n;
        }

        static void HandleCommands(string command)
        {
            Console.Clear();

            switch (command)
            {
                case "play":
                    output?.Play();
                    playing = true;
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

                if (songs.Any(s => s.Name == name)) continue;
                if (name.Contains('-'))
                {
                    int miejsce = name.IndexOf('-');
                    string autor = name.Substring(0, miejsce).Trim();
                    name = name.Substring(miejsce + 1).Trim();

                    AddSong(autor, name, 0, file);
                }
                else
                {
                    AddSong("Unknown", name, 0, file);
                }
            }
        }

        static void Main(string[] args)
        {
            Console.Title = "Spotifaj";
            SetEmptySong();
            LoadFromFolder();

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

                if (!shouldDisplay) {

                    

                    string choice = Console.ReadLine();

                    if(choice == "back")
                    {
                        Console.Clear();
                        shouldDisplay = true;
                    } else

                    if(choice == "next")
                    {
                        currentStrona++;
                        ListSongs(currentStrona);
                    } else

                    if (choice == "last")
                    {
                        if(currentStrona > 0)
                        {
                            currentStrona--;
                            ListSongs(currentStrona);
                        }
                       
                    } else


                    if (int.TryParse(choice, out int number))
                    {
                        if(number >= songs.Count || number < 0)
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
            }
        }
    }
}