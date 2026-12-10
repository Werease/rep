namespace Anybyte.Contracts;
public record RepoFacts(
    Dictionary<string, long> LanguageBytes,
    string[] Stack,
    bool Documentation,
    bool Tests,
    bool License,
    bool Lockfile,
    bool Launch,
    bool SecretFiles,
    int Files,
    long Bytes);
