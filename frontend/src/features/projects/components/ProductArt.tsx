import {
  ArrowRight,
  ArrowUpRight,
  BarChart3,
  Command,
  Layers,
  LayoutGrid,
  MoreHorizontal,
  MousePointer2,
  Plus,
  Terminal,
} from "lucide-react";

export function ProductArt({
  kind = "orbit",
  large = false,
  title,
}: {
  kind?: string;
  large?: boolean;
  title?: string;
}) {
  if (kind.startsWith("/media/"))
    return (
      <div className={"product-art uploaded " + (large ? "large" : "")}>
        <img src={kind} alt={title || "Скриншот проекта"} loading="lazy" />
      </div>
    );
  return (
    <div
      className={`product-art art-${kind} ${large ? "large" : ""}`}
      aria-label={`Превью ${title || kind}`}
    >
      {kind === "orbit" ? (
        <>
          <div className="art-orbit-ring" />
          <div className="mini-window analytics">
            <div className="mini-nav">
              <span className="mini-brand">
                <Command size={12} /> orbit
              </span>
              <span>
                Overview <MoreHorizontal size={12} />
              </span>
            </div>
            <div className="mini-layout">
              <div className="mini-sidebar">
                <LayoutGrid />
                <BarChart3 />
                <Layers />
              </div>
              <div className="mini-main">
                <div className="mini-title">
                  Your growth, at a glance <span>Last 30 days⌄</span>
                </div>
                <div className="mini-metrics">
                  <div>
                    Visitors
                    <strong>
                      24,892 <em>↗ 18.4%</em>
                    </strong>
                  </div>
                  <div>
                    Page views
                    <strong>
                      86,204 <em>↗ 12.8%</em>
                    </strong>
                  </div>
                </div>
                <div className="mini-chart">
                  <svg viewBox="0 0 300 85" preserveAspectRatio="none">
                    <defs>
                      <linearGradient
                        id={"chart-" + (large ? "lg" : "sm")}
                        x1="0"
                        y1="0"
                        x2="0"
                        y2="1"
                      >
                        <stop stopColor="#315bff" stopOpacity=".25" />
                        <stop offset="1" stopColor="#315bff" stopOpacity="0" />
                      </linearGradient>
                    </defs>
                    <path
                      d="M0 72L20 67 35 71 52 45 70 54 85 40 100 48 118 25 132 34 152 18 170 25 185 16 199 30 220 15 235 21 250 5 265 16 282 9 300 0V85H0Z"
                      fill={`url(#chart-${large ? "lg" : "sm"})`}
                    />
                    <path
                      d="M0 72L20 67 35 71 52 45 70 54 85 40 100 48 118 25 132 34 152 18 170 25 185 16 199 30 220 15 235 21 250 5 265 16 282 9 300 0"
                      stroke="#315bff"
                      strokeWidth="2"
                      fill="none"
                    />
                  </svg>
                </div>
                <div className="mini-axis">
                  <span>01 окт</span>
                  <span>15 окт</span>
                  <span>30 окт</span>
                </div>
              </div>
            </div>
          </div>
        </>
      ) : kind === "formly" ? (
        <>
          <div className="art-grid" />
          <div className="formly-decoration one" />
          <div className="formly-decoration two" />
          <div className="mini-form">
            <span className="mini-eyebrow">
              formly<span>✳</span>
            </span>
            <div className="form-step">01 / 04</div>
            <h4>
              Great things start
              <br />
              with a conversation.
            </h4>
            <p>Как вас зовут?</p>
            <div className="mini-input">
              Александр <span>│</span>
            </div>
            <div className="mini-submit">
              Продолжить <ArrowRight size={10} />
            </div>
            <div className="mini-form-bottom">Made with ♥ and formly</div>
          </div>
          <MousePointer2 className="art-cursor" fill="#f6b657" />
        </>
      ) : kind === "neuro" ? (
        <>
          <div className="neuro-orb" />
          <div className="mini-window neuro-window">
            <div className="neuro-side">
              <Command size={15} />
              <Plus size={12} />
              <Layers size={12} />
              <MoreHorizontal size={12} />
            </div>
            <div className="neuro-body">
              <div className="mini-nav">
                <b>NeuroDesk</b>
                <span>Workspace ⌄</span>
              </div>
              <div className="neuro-star">✳</div>
              <h4>
                A little spark.
                <br />
                Endless possibilities.
              </h4>
              <div className="neuro-options">
                <span>✦ Write something</span>
                <span>↗ Explore an idea</span>
              </div>
              <div className="neuro-input">
                Ask anything…
                <ArrowUpRight size={12} />
              </div>
            </div>
          </div>
        </>
      ) : kind === "flow" ? (
        <>
          <div className="mini-window flow-window">
            <div className="mini-nav">
              <b>◧ flowboard</b>
              <span>My workspace</span>
            </div>
            <h4>Make room for good work.</h4>
            <div className="kanban">
              {["To do", "In progress", "Done"].map((name, i) => (
                <div key={name}>
                  <b>
                    <i /> {name} <small>{3 - i}</small>
                  </b>
                  {Array.from({ length: 3 - i }, (_, j) => (
                    <div className="kanban-item" key={j}>
                      <em
                        style={{
                          background: ["#e5dcfc", "#d9eedc", "#ffe4cf"][i],
                        }}
                      />
                      {["Design system", "Product research", "Landing page"][j]}
                      <span />
                      <span />
                      <small>◉　▣</small>
                    </div>
                  ))}
                </div>
              ))}
            </div>
          </div>
        </>
      ) : kind === "shop" ? (
        <>
          <div className="mini-window shop-window">
            <div className="mini-nav">
              <b>
                shopkit<span>®</span>
              </b>
              <span>Shop　About　 ♧</span>
            </div>
            <div className="shop-banner">
              <span>
                Less, but better.
                <br />
                <b>Everyday essentials.</b>
              </span>
              <div className="shop-object" />
            </div>
            <div className="shop-products">
              <div>
                <i />
                <span>Everyday tote</span>
              </div>
              <div>
                <i />
                <span>Studio mug</span>
              </div>
              <div>
                <i />
                <span>The notebook</span>
              </div>
            </div>
          </div>
        </>
      ) : kind === "commit" ? (
        <>
          <div className="commit-square">
            <Terminal />
            <span>
              commitly<span>_</span>
            </span>
          </div>
          <div className="commit-dots">
            {Array.from({ length: 56 }, (_, i) => (
              <i key={i} style={{ opacity: 0.15 + ((i * 7) % 9) / 10 }} />
            ))}
          </div>
          <span className="commit-caption">small commits. big progress.</span>
        </>
      ) : kind === "pulse" ? (
        <>
          <div className="pulse-brand">
            pulse<span>ui</span>
          </div>
          <div className="pulse-parts">
            <span>
              Make it yours <ArrowUpRight />
            </span>
            <div>
              <span className="pill">Design ✳</span>
              <span className="pill">⌘ K</span>
            </div>
            <div className="pulse-toggle" />
            <div className="pulse-bars">
              <i />
              <i />
              <i />
            </div>
          </div>
        </>
      ) : (
        <>
          <div className="wander-circle" />
          <div className="mini-phone">
            <div className="phone-notch" />
            <p>Hey, explorer ☀</p>
            <h4>Where to next?</h4>
            <div className="phone-landscape">
              <span>
                Италия
                <br />
                <b>Dolomites</b>
              </span>
            </div>
            <span className="phone-label">Your next adventure ↗</span>
            <div className="phone-tabs">⌂　⌕　♡　◉</div>
          </div>
        </>
      )}
    </div>
  );
}
