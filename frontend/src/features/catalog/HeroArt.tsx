import { useEffect, useRef } from "react";

export function HeroArt() {
  const artRef = useRef<HTMLDivElement>(null);
  useEffect(() => {
    const art = artRef.current;
    if (!art) return;
    if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;
    const animation = art.querySelector<HTMLElement>(".hero-animation");
    if (!animation) return;
    const handlePointerMove = (event: PointerEvent) => {
      const bounds = art.getBoundingClientRect();
      const x = ((event.clientX - bounds.left) / bounds.width - 0.5) * 2;
      const y = ((event.clientY - bounds.top) / bounds.height - 0.5) * 2;
      animation.style.setProperty(
        "--pointer-x",
        `${Math.max(-1, Math.min(1, x))}`,
      );
      animation.style.setProperty(
        "--pointer-y",
        `${Math.max(-1, Math.min(1, y))}`,
      );
    };
    const resetPointer = () => {
      animation.style.setProperty("--pointer-x", "0");
      animation.style.setProperty("--pointer-y", "0");
    };
    art.addEventListener("pointermove", handlePointerMove, { passive: true });
    art.addEventListener("pointerleave", resetPointer);
    return () => {
      art.removeEventListener("pointermove", handlePointerMove);
      art.removeEventListener("pointerleave", resetPointer);
    };
  }, []);
  return (
    <div className="hero-art" ref={artRef} aria-hidden="true">
      <div className="hero-animation">
        <div className="anybyte-hero-stage">
          <div className="anybyte-hero-ab-wrap">
            <svg viewBox="0 0 430 310" aria-hidden="true">
              <path
                className="ab-glyph-a"
                pathLength="1000"
                d="M144 252 L58 252 L58 132 L178 132 L178 270"
              />
              <path
                className="ab-glyph-b"
                pathLength="1000"
                d="M230 42 L230 252 L350 252 L350 132 L248 132"
              />
              <g className="ab-lime-spark">
                <line x1="332" y1="26" x2="332" y2="82" />
                <line x1="304" y1="54" x2="360" y2="54" />
                <line x1="312" y1="34" x2="352" y2="74" />
                <line x1="352" y1="34" x2="312" y2="74" />
              </g>
            </svg>
          </div>
          <div className="anybyte-code-card">
            <div className="code-card-header">
              <span className="code-dots">
                <i /> <i /> <i />
              </span>
              <span>next-chapter.ts</span>
              <span>&gt;_</span>
            </div>
            <div>
              <b>const</b> project = {"{"}
            </div>
            <div className="code-indent">
              idea: <em>'something great'</em>,
            </div>
            <div className="code-indent">
              status: <em>'ready for you'</em>,
            </div>
            <div className="code-indent">
              nextChapter: <strong>true</strong>
            </div>
            <div>{"};"}</div>
            <div className="code-comment">// Всё только начинается.</div>
          </div>
          <div className="anybyte-next-badge">
            <div className="next-badge-check">✓</div>
            <div>
              <small>Хорошим идеям нужен следующий шаг.</small>
              <b>
                Новая глава — за вами <span>↗</span>
              </b>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
