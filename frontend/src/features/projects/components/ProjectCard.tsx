import {
  ArrowRight,
  ArrowUpRight,
  GitBranch,
  Heart,
  Sparkles,
} from "lucide-react";
import { Link } from "react-router-dom";
import { date, money } from "../../../shared/lib/format";
import type { Project } from "../types";
import { LanguageBar } from "./LanguageBar";
import { ProductArt } from "./ProductArt";

export function ProjectCard({
  project: p,
  favorite,
  onFavorite,
}: {
  project: Project;
  favorite: boolean;
  onFavorite: (p: Project) => void;
}) {
  return (
    <article className="project-card">
      <div className="card-art">
        <Link to={"/projects/" + p.id} tabIndex={-1} aria-hidden="true">
          <ProductArt kind={p.cover} title={p.title} />
        </Link>
        <button
          className={"favorite-button " + (favorite ? "active" : "")}
          onClick={() => onFavorite(p)}
          aria-label={favorite ? "Убрать из избранного" : "В избранное"}
          aria-pressed={favorite}
        >
          <Heart size={18} fill={favorite ? "currentColor" : "none"} />
        </button>
      </div>
      <div className="card-content">
        <div className="card-meta">
          <span>{p.category}</span>
          <span className="stage-dot">{p.stage}</span>
        </div>
        <div className="card-title">
          <Link to={"/projects/" + p.id}>{p.title}</Link>
          <ArrowUpRight size={19} />
        </div>
        <p className="card-description">{p.tagline}</p>
        <div className="stack-tags">
          {p.stack.slice(0, 3).map((s) => (
            <span key={s}>{s}</span>
          ))}
        </div>
        <LanguageBar languages={p.languages} />
        <div className="card-audit">
          <span>
            <Sparkles size={13} />
            <b>{p.auditScore ?? "—"}</b>
            <span>/100</span>
          </span>
          <span>
            {p.source === "demo"
              ? "Демо-аудит"
              : p.auditScore
                ? "Комплектация"
                : "Без аудита"}
          </span>
          <span title={"Обновление кода: " + date(p.codeUpdatedAt)}>
            <GitBranch size={12} />
            {new Date(p.codeUpdatedAt).toLocaleDateString("ru-RU", {
              day: "numeric",
              month: "short",
            })}
          </span>
        </div>
        <div className="card-footer">
          <strong>{money(p.price)}</strong>
          <Link to={"/projects/" + p.id} aria-label={"Подробнее о " + p.title}>
            <ArrowRight size={18} />
          </Link>
        </div>
      </div>
    </article>
  );
}
