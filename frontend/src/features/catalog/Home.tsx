import {
  ArrowRight,
  ArrowUpRight,
  Search,
  SlidersHorizontal,
} from "lucide-react";
import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useApp } from "../../app/AppContext";
import { api } from "../../shared/api/client";
import { Button } from "../../shared/ui/Button";
import { ProjectCard } from "../projects/components/ProjectCard";
import type { Project } from "../projects/types";
import { HeroArt } from "./HeroArt";
import type { Result } from "./types";

export function Home() {
  const { favorites, toggleFavorite, version } = useApp();
  const [featured, setFeatured] = useState<Project[]>([]),
    [search, setSearch] = useState("");
  const nav = useNavigate();
  useEffect(() => {
    const controller = new AbortController();
    api<Result>("/projects?featured=true&size=3", { signal: controller.signal })
      .then((d) => {
        if (!controller.signal.aborted) setFeatured(d.items);
      })
      .catch(() => {});
    return () => controller.abort();
  }, [version]);
  const searchSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    nav("/catalog?q=" + encodeURIComponent(search));
  };
  return (
    <>
      <div className="container">
        <section className="hero">
          <div className="hero-copy">
            <span className="eyebrow">
              <i />
              МЕСТО ДЛЯ ХОРОШИХ ПРОЕКТОВ
            </span>
            <h1>
              У хорошего кода
              <br />
              есть{" "}
              <span>
                продолжение<span className="headline-period">.</span>
              </span>
            </h1>
            <p>
              Найдите проект, который хочется развивать. Или передайте свой
              <br className="desktop-break" /> тому, кто сделает следующий шаг.
            </p>
            <div className="hero-buttons">
              <Link to="/catalog" className="button">
                Найти свой проект <ArrowUpRight size={18} />
              </Link>
              <Link to="/projects/new" className="hero-secondary">
                Продать свой <ArrowRight size={17} />
              </Link>
            </div>
          </div>
          <HeroArt />
        </section>
        <div className="discovery-bar">
          <form onSubmit={searchSubmit}>
            <Search size={21} />
            <input
              aria-label="Поиск проектов"
              placeholder="Каким будет ваш следующий проект?"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
            />
            <Button type="submit">
              Найти проект <ArrowRight size={16} />
            </Button>
          </form>
          <Link
            to="/catalog"
            className="filters-link"
            aria-label="Фильтры"
            title="Фильтры"
          >
            <SlidersHorizontal size={18} />
          </Link>
        </div>
        {featured.length > 0 && (
          <section className="section featured-section">
            <div className="section-heading">
              <div>
                <span className="section-kicker">СТОИТ ПРИСМОТРЕТЬСЯ</span>
                <h2>Хороший код. Большие возможности.</h2>
              </div>
              <Link className="text-link" to="/catalog?featured=true">
                Смотреть все <ArrowUpRight size={17} />
              </Link>
            </div>
            <div className="project-grid">
              {featured.map((p) => (
                <ProjectCard
                  key={p.id}
                  project={p}
                  favorite={favorites.includes(p.id)}
                  onFavorite={toggleFavorite}
                />
              ))}
            </div>
          </section>
        )}
        <section className="home-benefits" aria-label="Преимущества Anybyte">
          <div className="home-benefit-card buyer">
            <span className="home-benefit-label">Для покупателя</span>
            <h2>Начните с работающей основы</h2>
            <p>
              Выбирайте проект по делу: смотрите состав, задавайте вопросы и
              понимайте, что получаете.
            </p>
            <ul>
              <li>Экономите время на старте</li>
              <li>Видите стек и состояние проекта</li>
              <li>Обсуждаете детали напрямую с автором</li>
            </ul>
            <Link className="button home-benefit-action" to="/catalog">
              Купить проект <ArrowRight size={16} />
            </Link>
          </div>
          <div className="home-benefit-card seller">
            <span className="home-benefit-label">Для продавца</span>
            <h2>Дайте своей работе продолжение</h2>
            <p>
              Разместите проект и найдите человека, который сможет развить вашу
              идею дальше.
            </p>
            <ul>
              <li>Общаетесь с заинтересованными людьми</li>
              <li>Освобождаете время для следующего проекта</li>
            </ul>
            <Link
              className="button lime home-benefit-action"
              to="/projects/new"
            >
              Продать проект <ArrowUpRight size={16} />
            </Link>
          </div>
        </section>
      </div>
    </>
  );
}
