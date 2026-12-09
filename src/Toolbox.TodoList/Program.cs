using Toolbox.Core;

namespace Toolbox.TodoList
{
    public static class TodoListApp
    {
        private const string Banner = """
            _____     ____              _     _     _
            |_   _|__ |  _ \  ___       | |   (_)___| |_
            | |/ _ \| | | |/ _ \ _____| |   | / __| __|
            | | (_) | |_| | (_) |_____| |___| \__ \ |_
            |_|\___/|____/ \___/      |_____|_|___/\__|
            """;

        public static void Run()
        {
            WindowsGuard.EnsureWindows();
            ConsoleUi.WriteBanner(Banner, "To-Do List - by WeizenMehl", ConsoleColor.Cyan);

            string filePath = Path.Combine(AppPaths.AppDataDirectory, "todo.txt");
            TodoListService todoList = new();
            ConsoleUi.WriteInfo(todoList.LoadFromFile(filePath));

            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("Commands: add | list | delete | clear | save | load | exit");
                Console.Write("Input your command: ");
                string? rawCommand = ConsoleUi.CleanInput(Console.ReadLine());
                if (rawCommand is null)
                {
                    return;
                }
                string command = rawCommand.ToLowerInvariant();

                try
                {
                    switch (command)
                    {
                        case "add":
                            string task = ConsoleUi.PromptRequired("Add a To-Do");
                            todoList.Add(task);
                            ConsoleUi.WriteSuccess("Task added.");
                            break;

                        case "list":
                            Console.WriteLine(todoList.Display());
                            break;

                        case "delete":
                            if (todoList.Items.Count == 0)
                            {
                                ConsoleUi.WriteWarning("No tasks to delete.");
                                break;
                            }

                            Console.WriteLine(todoList.Display());
                            int index = ConsoleUi.PromptIntInRange("Enter task number to delete", 1, todoList.Items.Count);
                            todoList.DeleteAt(index - 1);
                            ConsoleUi.WriteSuccess("Task deleted.");
                            break;

                        case "clear":
                            todoList.Clear();
                            ConsoleUi.WriteSuccess("List cleared.");
                            break;

                        case "save":
                            ConsoleUi.WriteSuccess(todoList.SaveToFile(filePath));
                            break;

                        case "load":
                            ConsoleUi.WriteInfo(todoList.LoadFromFile(filePath));
                            break;

                        case "exit":
                            ConsoleUi.WriteInfo("Exiting To-Do List.");
                            return;

                        default:
                            ConsoleUi.WriteError("Invalid command.");
                            break;
                    }
                }
                catch (EndOfStreamException)
                {
                    return;
                }
                catch (Exception ex) when (ex is ArgumentException or IOException)
                {
                    ConsoleUi.WriteError($"Error: {ex.Message}");
                }
            }
        }
    }

    internal static class Program
    {
        public static void Main()
        {
            TodoListApp.Run();
        }
    }
}