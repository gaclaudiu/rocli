using Rocli.Packaging;

// Usage: <version> <owner/repo> <publisher> <sha256-x64> <sha256-arm64> <output-folder>
if (args.Length != 6)
{
    Console.Error.WriteLine("Usage: <version> <owner/repo> <publisher> <sha256-x64> <sha256-arm64> <output-folder>");
    return 2;
}

foreach (var (path, content) in Manifests.Create(new Release(args[0], args[1], args[2], args[3], args[4])))
{
    var target = Path.Combine(args[5], path);
    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
    File.WriteAllText(target, content);
    Console.WriteLine(target);
}

return 0;
