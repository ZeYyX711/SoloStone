#:property PublishAot=false
#nullable disable
// From the repo root: dotnet run --file tests/zhcn/Compare.cs -c Release -- <baseline plugin> <candidate plugin>
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;

if (args.Length != 2) throw new ArgumentException("Supply baseline and candidate plugin paths.");
var before = Assembly.LoadFile(Path.GetFullPath(args[0]));
var after = Assembly.LoadFile(Path.GetFullPath(args[1]));
const BindingFlags fields = BindingFlags.Static | BindingFlags.NonPublic;
var hot = new[] { "Level 17", "27 gold", "Page 4", "未翻译 FPS 73", "<color=red>中文</color>", "> Next opponent: Mage" };
var corpus = new HashSet<string>(hot, StringComparer.Ordinal) {
    null, "", "123", "中文", "<b>Level 12</b>", "<broken", "NEW  Progression", "Card back: Progression",
    "Match reward: 10 gold\n\nAchievements:\nLevel 3", "+12 Feats points\n20 gold", new string('a', 513)
};
foreach (var locale in new[] { "enUS", "zhCN" })
    corpus.UnionWith(JsonSerializer.Deserialize<Dictionary<string, string>>(
        File.ReadAllText($"data/ui-strings/{locale}.json")).Values);
foreach (var assembly in new[] { before, after })
    foreach (var type in new[] { "ZhTranslator", "ShopZhCN", "AchievementsZhCN" })
        foreach (var field in assembly.GetType(type, true).GetFields(fields))
            if (field.FieldType == typeof(Dictionary<string, string>)) {
                var map = (Dictionary<string, string>)field.GetValue(null);
                corpus.UnionWith(map.Keys);
                corpus.UnionWith(map.Values);
            }

long Measure(string name, Func<string,string> translate)
{
    foreach (string value in hot) translate(value);
    long start = Stopwatch.GetTimestamp();
    long allocated = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 1000; i++)
        foreach (string value in hot) translate(value);
    long bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
    Console.WriteLine($"{name} 6000 calls, {Stopwatch.GetElapsedTime(start).TotalMilliseconds:F2} ms, {bytes} bytes");
    return bytes;
}

var allocating = new List<string>();
foreach (string method in new[] { "Translate", "TranslateOverlay" })
{
    Func<string, string> Bind(Assembly a) => a.GetType("ZhTranslator", true).GetMethod(method, fields)
        .CreateDelegate<Func<string,string>>();
    var reference = Bind(before);
    var candidate = Bind(after);
    foreach (string input in corpus) {
        string expected = reference(input);
        if (candidate(input) != expected || candidate(input) != expected)
            throw new Exception($"{method} mismatch for {input}");
    }
    Console.WriteLine($"{method} matched {corpus.Count} inputs, cold and repeated");
    for (int i = 0; i < 4200; i++)
        if (candidate("Level " + i) != "等级 " + i) throw new Exception("Eviction changed a level label");
    foreach (var label in hot)
        if (candidate(label) != reference(label)) throw new Exception("Eviction changed " + label);
    Measure("baseline", reference);
    if (Measure("candidate", candidate) > 1024)
        allocating.Add(method);
}
if (allocating.Count != 0)
    throw new Exception("Repeated short labels still allocate in " + string.Join(", ", allocating));
