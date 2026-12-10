import { languageColors } from "../constants";

export function LanguageBar({
  languages,
  full = false,
}: {
  languages: Record<string, number>;
  full?: boolean;
}) {
  return (
    <div className={"languages " + (full ? "full" : "")}>
      <div className="language-bar">
        {Object.entries(languages).map(([name, value]) => (
          <span
            key={name}
            title={`${name} — ${value}%`}
            style={{
              width: value + "%",
              background: languageColors[name] || "#8093b5",
            }}
          />
        ))}
      </div>
      <div className="language-legend">
        {Object.entries(languages)
          .slice(0, full ? 20 : 3)
          .map(([name, value]) => (
            <span key={name}>
              <i style={{ background: languageColors[name] || "#8093b5" }} />
              {name} <b>{value}%</b>
            </span>
          ))}
      </div>
    </div>
  );
}
