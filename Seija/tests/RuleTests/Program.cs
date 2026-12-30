using RuleTests;

ModelDb.Load(typeof(ModelDb).Assembly, typeof(Character).Assembly);
RuleSet.Register();
CardSet.Register();
ContentSet.Register();
return await Suite.Run();

namespace RuleTests
{
    internal static class Suite
    {
        private static readonly List<(string Name, Func<Task> Body)> s_tests = [];

        public static void Test(string name, Func<Task> body) => s_tests.Add((name, body));

        public static void Equal<T>(T expected, T actual, string what)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception($"{what}: expected {expected}, got {actual}");
        }

        public static async Task<int> Run()
        {
            int failed = 0;
            foreach ((string name, Func<Task> body) in s_tests)
            {
                try
                {
                    await body();
                }
                catch (Exception e)
                {
                    failed++;
                    Console.WriteLine($"FAIL {name}: {(e.GetType() == typeof(Exception) ? e.Message : e.ToString())}");
                }
            }

            Console.WriteLine($"{s_tests.Count - failed}/{s_tests.Count} tests passed");
            return failed == 0 ? 0 : 1;
        }
    }
}
