import {
  ArrowUpRight,
  Calendar,
  Check,
  ChevronRight,
  ExternalLink,
  Eye,
  Flag,
  GitBranch,
  Github,
  Heart,
  Info,
  Lock,
  MessageSquare,
  Package,
  ShieldCheck,
  Sparkles,
} from "lucide-react";
import { useEffect, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { useApp } from "../../app/AppContext";
import { api, post } from "../../shared/api/client";
import { date, money } from "../../shared/lib/format";
import { Avatar } from "../../shared/ui/Avatar";
import { Button } from "../../shared/ui/Button";
import { Empty, Loading } from "../../shared/ui/Feedback";
import { Modal } from "../../shared/ui/Modal";
import { githubRepositoryUrl } from "../github/github";
import { LanguageBar } from "./components/LanguageBar";
import { ProductArt } from "./components/ProductArt";
import { Status } from "./components/Status";
import type { Project } from "./types";

export function ProjectPage() {
  const { id } = useParams();
  const { session, run, toast, favorites, toggleFavorite } = useApp();
  const [project, setProject] = useState<Project>(),
    [error, setError] = useState(""),
    [tab, setTab] = useState("overview"),
    [image, setImage] = useState(""),
    [report, setReport] = useState(false),
    [reason, setReason] = useState(""),
    [busy, setBusy] = useState(false);
  const nav = useNavigate();
  useEffect(() => {
    setProject(undefined);
    setError("");
    api<Project>("/projects/" + id)
      .then((p) => {
        setProject(p);
        setImage(p.cover);
      })
      .catch((e) => setError(e.message));
  }, [id]);
  const chat = (offer = false) =>
    run(async () => {
      setBusy(true);
      try {
        const chat = await post("/conversations", { projectId: id });
        nav("/messages/" + chat.id + (offer ? "?offer=true" : ""));
      } catch (e) {
        toast((e as Error).message);
      } finally {
        setBusy(false);
      }
    });
  if (error)
    return (
      <div className="container">
        <Empty title={error}>
          <Link className="button" to="/catalog">
            Вернуться в каталог
          </Link>
        </Empty>
      </div>
    );
  if (!project) return <Loading />;
  const p = project;
  const owner = session.user?.id === p.sellerId;
  return (
    <div className="container project-page">
      <div className="breadcrumbs">
        <Link to="/">Главная</Link>
        <ChevronRight size={13} />
        <Link to="/catalog">Каталог</Link>
        <ChevronRight size={13} />
        <span>{p.title}</span>
      </div>
      <div className="detail-heading">
        <div>
          <div className="detail-badges">
            <span className="tag">{p.category}</span>
            <span className="tag">{p.stage}</span>
            {p.source === "demo" && (
              <span className="tag demo-tag">Демо-проект</span>
            )}
            <Status status={p.status} />
          </div>
          <h1>
            {p.title}
            <span className="blue-dot">.</span>
          </h1>
          <p>{p.tagline}</p>
        </div>
        <button
          className={
            "button secondary favorite-detail " +
            (favorites.includes(p.id) ? "favorite-active" : "")
          }
          onClick={() => toggleFavorite(p)}
        >
          <Heart
            size={18}
            fill={favorites.includes(p.id) ? "currentColor" : "none"}
          />
          {favorites.includes(p.id) ? "В избранном" : "В избранное"}
        </button>
      </div>
      <div className="detail-layout">
        <div className="detail-main">
          <div className="detail-preview">
            <ProductArt kind={image} large title={p.title} />
          </div>
          <div className="screenshot-strip">
            {[p.cover, ...p.screenshots].map((cover, i) => (
              <button
                className={image === cover ? "selected" : ""}
                key={cover + i}
                onClick={() => setImage(cover)}
                aria-label={"Скриншот " + (i + 1)}
              >
                <ProductArt kind={cover} title={p.title} />
              </button>
            ))}
            {p.demoUrl && (
              <a href={p.demoUrl} target="_blank" rel="noopener noreferrer">
                <ExternalLink size={20} />
                <span>Открыть демо</span>
              </a>
            )}
          </div>
          <div className="detail-tabs" role="tablist">
            {[
              ["overview", "О проекте"],
              ["tech", "Технологии"],
              ["audit", "Аудит"],
              ["assets", "Активы и права"],
            ].map(([value, label]) => (
              <button
                key={value}
                role="tab"
                aria-selected={tab === value}
                onClick={() => setTab(value)}
                className={tab === value ? "active" : ""}
              >
                {label}
                {value === "audit" && <Sparkles size={13} />}
              </button>
            ))}
          </div>
          <div className="detail-section" role="tabpanel">
            {tab === "overview" ? (
              <>
                <h2>Идея, которая ждёт продолжения</h2>
                <div className="prose">{p.description}</div>
                <div className="detail-facts">
                  <span>
                    <Calendar size={17} />
                    <small>Добавлен</small>
                    <b>{date(p.createdAt)}</b>
                  </span>
                  <span>
                    <GitBranch size={17} />
                    <small>Код обновлён</small>
                    <b>{date(p.codeUpdatedAt)}</b>
                  </span>
                  <span>
                    <Eye size={17} />
                    <small>Просмотры</small>
                    <b>{p.views}</b>
                  </span>
                </div>
              </>
            ) : tab === "tech" ? (
              <>
                <h2>На чём всё построено</h2>
                <p className="muted">
                  Стек определяется по зависимостям и конфигурации отдельно от
                  языков.
                </p>
                <div className="stack-tags large-tags">
                  {p.stack.length ? (
                    p.stack.map((s) => <span key={s}>{s}</span>)
                  ) : (
                    <span>Стек пока не определён</span>
                  )}
                </div>
                <h3>Распределение языков</h3>
                {Object.keys(p.languages).length ? (
                  <LanguageBar languages={p.languages} full />
                ) : (
                  <p className="muted">Нет данных об исходных файлах.</p>
                )}
                <p className="hint">
                  {p.source === "demo"
                    ? "Демонстрационные проценты, репозиторий не анализировался."
                    : p.source === "github"
                      ? "По объёму кода из GitHub Languages API."
                      : "По размерам исходных файлов ZIP, без каталогов зависимостей и сборки."}
                </p>
                <h3>Сторонние зависимости</h3>
                <p className="prose">{p.dependencies}</p>
                {p.repository && (
                  <a
                    className="text-link repository-url"
                    href={githubRepositoryUrl(p.repository)}
                    target="_blank"
                    rel="noopener noreferrer"
                  >
                    <Github size={17} />
                    {githubRepositoryUrl(p.repository)}
                    <ArrowUpRight size={16} />
                  </a>
                )}
                {p.privateRepository && (
                  <div className="info-panel compact">
                    <Lock size={20} />
                    <p>
                      Репозиторий приватный. Публикация объявления не открывает
                      доступ к исходному коду.
                    </p>
                  </div>
                )}
              </>
            ) : tab === "audit" ? (
              <>
                <div className="audit-detail-heading">
                  <div>
                    <span className="section-kicker">
                      <Sparkles size={15} />
                      {p.source === "demo" ? "ДЕМОНСТРАЦИЯ" : "ОБЗОР ПРОЕКТА"}
                    </span>
                    <h2>Больше контекста. Меньше догадок.</h2>
                  </div>
                  <span className="score-bubble">
                    {p.auditScore ?? "—"}
                    <small>/ 100</small>
                  </span>
                </div>
                <p>{p.auditSummary}</p>
                <p className="hint">
                  Дата аудита: {date(p.auditAt)} · Уверенность:{" "}
                  {p.source === "demo"
                    ? "демонстрация"
                    : "ограниченная; выводы требуют проверки"}
                </p>
                <div className="notice">
                  <Info size={19} />
                  <p>
                    {p.source === "demo"
                      ? "Этот балл и выводы вымышлены и показывают возможности интерфейса. Реального анализа репозитория не было."
                      : "Балл отражает комплектацию: документацию, признаки тестов и конфигурацию. Если выполнено ИИ-ревью кода, его замечания требуют проверки человеком. Полный отчёт с покрытием и цитатами доступен автору аудита."}
                  </p>
                </div>
                <div className="audit-checklist">
                  {[
                    "Структура и состав проекта",
                    "Документация и признаки тестов",
                    "Зависимости и запуск",
                    "Риски и рекомендации",
                  ].map((x) => (
                    <div key={x}>
                      <ShieldCheck size={18} />
                      {x}
                      <span>{p.auditScore ? "В сводке" : "Не проверено"}</span>
                    </div>
                  ))}
                </div>
                <p className="muted">
                  Без данных о выручке, расходах и спросе реальную
                  рентабельность определить невозможно. Цена объявления
                  установлена продавцом.
                </p>
                {owner && (
                  <Link className="button secondary" to="/dashboard?tab=audits">
                    Открыть полные отчёты <ArrowUpRight size={16} />
                  </Link>
                )}
              </>
            ) : (
              <>
                <h2>Что переходит в ваши руки</h2>
                <div className="asset-grid">
                  {p.assets.map((a) => (
                    <div key={a}>
                      <Package size={19} />
                      {a}
                      <Check size={15} />
                    </div>
                  ))}
                </div>
                <h3>Лицензия и передача прав</h3>
                <p className="prose">{p.license}</p>
                <div className="notice">
                  <ShieldCheck size={20} />
                  <p>
                    {p.rightsConfirmed
                      ? "Продавец заявил, что обладает правом продажи. Это заявление не является независимой юридической проверкой."
                      : "Права продавца пока не заявлены."}{" "}
                    Уточните лицензии сторонних компонентов и условия передачи в
                    договоре.
                  </p>
                </div>
                <p className="muted">
                  Встроенная передача прав и оплата пока не поддерживаются.
                  Согласуйте договор, расчёты и передачу активов самостоятельно.
                </p>
              </>
            )}
          </div>
        </div>
        <aside className="purchase-sidebar">
          <div className="purchase-card">
            <span className="section-kicker">ЦЕНА ПРОДАВЦА</span>
            <div className="purchase-price">{money(p.price)}</div>
            <p className="price-note">
              Хорошая основа для вашего следующего шага.
            </p>
            {owner ? (
              <Link
                className="button full-width"
                to={"/projects/" + p.id + "/edit"}
              >
                Управлять проектом <ArrowUpRight size={17} />
              </Link>
            ) : p.status === "selling" ? (
              <>
                <Button
                  className="full-width"
                  disabled={busy}
                  onClick={() => chat()}
                >
                  <MessageSquare size={17} />
                  Написать продавцу
                </Button>
                <Button
                  variant="secondary full-width"
                  disabled={busy}
                  onClick={() => chat(true)}
                >
                  Предложить цену <ArrowUpRight size={17} />
                </Button>
              </>
            ) : (
              <div className="notice">Проект уже не продаётся</div>
            )}
            <div className="purchase-includes">
              <ShieldCheck size={16} />
              <span>
                Сначала обсудите детали.
                <br />
                Расчёты — вне платформы.
              </span>
            </div>
            <div className="purchase-divider" />
            <Link to={"/users/" + p.seller.id} className="seller-profile">
              <Avatar name={p.seller.name} src={p.seller.avatarUrl} />
              <span>
                <strong>{p.seller.name}</strong>
                <small>
                  Автор проекта <ArrowUpRight size={11} />
                </small>
              </span>
            </Link>
            <p className="seller-bio">{p.seller.bio}</p>
            {p.seller.githubLogin && (
              <span className="seller-github">
                <Github size={14} />
                {p.seller.githubLogin}
                {p.source === "demo" && " · демо"}
              </span>
            )}
          </div>
          <div className="private-note">
            <Lock size={19} />
            <div>
              <strong>Исходники под защитой</strong>
              <p>
                В каталоге — описание и безопасная сводка. Доступ к коду
                обсуждается с автором.
              </p>
            </div>
          </div>
          <button
            className="report-button"
            onClick={() => run(() => setReport(true))}
          >
            <Flag size={14} />
            Пожаловаться на объявление
          </button>
        </aside>
      </div>
      {report && (
        <Modal title="Сообщить о проблеме" onClose={() => setReport(false)}>
          <p className="muted">
            Укажите, что не так с объявлением «{p.title}».
          </p>
          <form
            className="form-stack"
            onSubmit={async (e) => {
              e.preventDefault();
              try {
                await post("/reports", { projectId: p.id, reason });
                setReport(false);
                toast("Жалоба отправлена модератору");
              } catch (e) {
                toast((e as Error).message);
              }
            }}
          >
            <textarea
              required
              minLength={3}
              maxLength={2000}
              value={reason}
              onChange={(e) => setReason(e.target.value)}
              placeholder="Причина жалобы"
            />
            <Button type="submit">Отправить жалобу</Button>
          </form>
        </Modal>
      )}
    </div>
  );
}
