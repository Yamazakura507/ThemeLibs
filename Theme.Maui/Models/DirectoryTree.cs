namespace Theme.Maui.Models
{
    internal sealed record DirectoryTree(IReadOnlyList<string> Directories, IReadOnlyList<string> Files);
}
