using System.Text;

namespace Toolbox.TodoList
{
    public sealed class TodoListService
    {
        private readonly List<string> _items = [];

        public IReadOnlyList<string> Items => _items;

        public void Add(string? item)
        {
            if (string.IsNullOrWhiteSpace(item))
            {
                throw new ArgumentException("Task is not allowed to be empty.", nameof(item));
            }

            _items.Add(item.Trim());
        }

        public void DeleteAt(int index)
        {
            if (index < 0 || index >= _items.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), "Invalid task index.");
            }

            _items.RemoveAt(index);
        }

        public void Clear()
        {
            _items.Clear();
        }

        public string SaveToFile(string filePath)
        {
            string? directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllLines(filePath, _items, Encoding.UTF8);
            return $"Saved {_items.Count} task(s) to '{filePath}'.";
        }

        public string LoadFromFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                return "No saved task file found. Starting with an empty list.";
            }

            string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
            _items.Clear();

            foreach (string line in lines)
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    _items.Add(line.Trim());
                }
            }

            return $"Loaded {_items.Count} task(s) from '{filePath}'.";
        }

        public string Display()
        {
            if (_items.Count == 0)
            {
                return "No tasks found.";
            }

            StringBuilder result = new();
            for (int i = 0; i < _items.Count; i++)
            {
                result.AppendLine($"{i + 1}. {_items[i]}");
            }

            return result.ToString().TrimEnd();
        }
    }
}