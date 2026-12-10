import { useState } from "react";

export function Avatar({
  name,
  size = "",
  src,
}: {
  name: string;
  size?: string;
  src?: string | null;
}) {
  const [failedSrc, setFailedSrc] = useState<string>();
  return (
    <span
      className={"avatar " + size}
      style={
        {
          "--avatar-hue": (name.charCodeAt(0) * 17) % 360,
        } as React.CSSProperties
      }
    >
      {src && src !== failedSrc ? (
        <img src={src} alt="" onError={() => setFailedSrc(src)} />
      ) : (
        name
          .split(" ")
          .map((x) => x[0])
          .slice(0, 2)
          .join("")
      )}
    </span>
  );
}
