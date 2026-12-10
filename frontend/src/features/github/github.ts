export function githubRepositoryUrl(value?: string | null): string {
  if (!value) return "";
  let name = value.trim();
  if (name.startsWith("https://github.com/")) {
    try {
      const url = new URL(name);
      if (
        url.origin !== "https://github.com" ||
        url.username ||
        url.password ||
        url.search ||
        url.hash
      )
        return "";
      name = url.pathname.slice(1);
    } catch {
      return "";
    }
  }
  name = name.replace(/\/$/, "");
  const parts = name.split("/");
  if (
    parts.length !== 2 ||
    parts.some(
      (part) =>
        !/^[A-Za-z0-9_.-]+$/.test(part) || part === "." || part === "..",
    )
  )
    return "";
  return "https://github.com/" + name;
}
