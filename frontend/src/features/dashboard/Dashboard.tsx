import { Pagination } from "../../shared/ui/Pagination";
import {
  ArrowUpRight,
  Bell,
  Check,
  Code2,
  Edit3,
  Eye,
  EyeOff,
  LayoutDashboard,
  MessageSquare,
  Package,
  Plus,
  Sparkles,
} from "lucide-react";
import { useEffect, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { useApp } from "../../app/AppContext";
import { apiPage, post } from "../../shared/api/client";
import { date, money } from "../../shared/lib/format";
import { Button } from "../../shared/ui/Button";
import { Empty, ErrorBox, Loading } from "../../shared/ui/Feedback";
import { Modal } from "../../shared/ui/Modal";
import { AuditReport } from "../audits/AuditReport";
import type { Audit } from "../audits/types";
import type { Notification } from "../messages/types";
import { ProductArt } from "../projects/components/ProductArt";
import { Status } from "../projects/components/Status";
import type { Project } from "../projects/types";

export function Dashboard() {
  const { session, version, toast } = useApp();
  const [data, setData] = useState<{
      stats: { projects: number; selling: number; views: number; audits: number };
      projects: Project[];
      audits: Audit[];
      notifications: Notification[];
    }>(),
    [error, setError] = useState(""),
    [params, setParams] = useSearchParams(),
    [report, setReport] = useState<Audit>();
  const tab = params.get("tab") || "projects";
  const [page, setPage] = useState(1), [more, setMore] = useState(false);
  const load = async (signal?: AbortSignal) => {
    try {
      const result = await apiPage<NonNullable<typeof data>>("/dashboard?" + tab + "-page=" + page, { signal });
      if (signal?.aborted) return;
      setData(result.data); setMore(result.headers.get("X-" + tab + "-Has-More") === "true"); setError("");
    } catch(e) { if (!signal?.aborted) setError((e as Error).message); }
  };
  useEffect(() => {
    const controller = new AbortController(); void load(controller.signal);
    return () => controller.abort();
  }, [version, session.user?.id, page, tab]);
  const state = async (p: Project, action: string) => {
    try {
      await post("/projects/" + p.id + "/state/" + action);
      await load();
      toast(
        action === "sold"
          ? "Проект отмечен проданным"
          : action === "hide"
            ? "Проект скрыт"
            : "Проект возвращён в каталог",
      );
    } catch (e) {
      toast((e as Error).message);
    }
  };
  return (
    <div className="container dashboard-page">
      <div className="page-heading">
        <div>
          <span className="section-kicker">ВАШЕ ПРОСТРАНСТВО</span>
          <h1>
            Хорошо, что вы здесь<span className="blue-dot">.</span>
          </h1>
          <p>{session.user?.name.split(" ")[0]}, у ваших идей всё впереди.</p>
        </div>
        <Link className="button" to="/projects/new">
          <Plus size={18} />
          Добавить проект
        </Link>
      </div>
      {error && <ErrorBox>{error}</ErrorBox>}
      <div className="dashboard-stats">
        <div>
          <span>
            Мои проекты
            <Code2 size={18} />
          </span>
          <strong>{data?.stats.projects ?? "—"}</strong>
          <small>Каждая идея чего-то стоит</small>
        </div>
        <div>
          <span>
            В продаже
            <Package size={18} />
          </span>
          <strong>
            {data?.stats.selling ?? "—"}
          </strong>
          <small>Открыты новым возможностям</small>
        </div>
        <div>
          <span>
            Просмотры
            <Eye size={18} />
          </span>
          <strong>
            {data?.stats.views.toLocaleString("ru-RU") ?? "—"}
          </strong>
          <small>Интерес к вашим проектам</small>
        </div>
        <div>
          <span>
            Аудиты
            <Sparkles size={18} />
          </span>
          <strong>
            {data?.stats.audits ?? "—"}
          </strong>
          <small>Больше ясности о вашем коде</small>
        </div>
      </div>
      <div className="workspace-tabs">
        {[
          ["projects", "Мои проекты", <LayoutDashboard size={16} />],
          ["audits", "История аудитов", <Sparkles size={16} />],
          ["notifications", "Уведомления", <Bell size={16} />],
        ].map(([value, label, icon]) => (
          <button
            key={String(value)}
            className={tab === value ? "active" : ""}
            onClick={() => { setPage(1); setParams({ tab: String(value) }); }}
          >
            {icon}
            {label}
            {value === "notifications" &&
              data?.notifications.some((n) => !n.read) && (
                <i className="unread-dot" />
              )}
          </button>
        ))}
        <Link to="/messages">
          <MessageSquare size={16} />
          Сообщения <ArrowUpRight size={14} />
        </Link>
      </div>
      {!data ? (
        <Loading />
      ) : tab === "projects" ? (
        <div className="workspace-panel">
          {data.projects.length ? (
            <>
              <div className="panel-heading">
                <h2>
                  Мои проекты <span>{data.projects.length}</span>
                </h2>
                <Link className="text-link" to="/profile">
                  Настройки профиля <ArrowUpRight size={14} />
                </Link>
              </div>
              <div className="project-table">
                {data.projects.map((p) => (
                  <div className="project-table-row" key={p.id}>
                    <Link
                      className="project-table-info"
                      to={"/projects/" + p.id}
                    >
                      <div className="table-cover">
                        <ProductArt kind={p.cover} />
                      </div>
                      <div>
                        <h3>{p.title}</h3>
                        <span>
                          {p.category} · {p.stage}
                        </span>
                        {p.reviewReason && (
                          <small className="review-reason">
                            Модерация: {p.reviewReason}
                          </small>
                        )}
                      </div>
                    </Link>
                    <div className="table-project-price">
                      {money(p.price)}
                      <small>
                        <Eye size={12} />
                        {p.views}
                      </small>
                    </div>
                    <Status status={p.status} />
                    <div className="table-actions">
                      {p.status !== "sold" && (
                        <Link
                          to={"/projects/" + p.id + "/edit"}
                          className="icon-button"
                          aria-label={"Редактировать " + p.title}
                        >
                          <Edit3 size={17} />
                        </Link>
                      )}
                      {p.status === "selling" && (
                        <button
                          className="icon-button"
                          title="Скрыть"
                          aria-label={"Скрыть " + p.title}
                          onClick={() => void state(p, "hide")}
                        >
                          <EyeOff size={17} />
                        </button>
                      )}
                      {p.status === "hidden" && (
                        <button
                          className="icon-button"
                          title="Вернуть в продажу"
                          aria-label={"Вернуть " + p.title}
                          onClick={() => void state(p, "resume")}
                        >
                          <Eye size={17} />
                        </button>
                      )}
                      {["selling", "hidden"].includes(p.status) && (
                        <button
                          className="button small secondary"
                          onClick={() => void state(p, "sold")}
                        >
                          <Check size={14} />
                          Продан
                        </button>
                      )}
                    </div>
                  </div>
                ))}
              </div>
            </>
          ) : (
            <Empty
              title="Самое время дать коду продолжение"
              description="Добавьте первый проект. Начать можно с черновика."
            >
              <Link className="button" to="/projects/new">
                <Plus size={16} />
                Добавить проект
              </Link>
            </Empty>
          )}
        </div>
      ) : tab === "audits" ? (
        <div className="workspace-panel">
          <div className="panel-heading">
            <h2>История аудитов</h2>
            <span className="hint">Полные отчёты доступны только вам</span>
          </div>
          {data.audits.length ? (
            <div className="audit-history">
              {data.audits.map((a) => (
                <div key={a.id}>
                  <span className={"audit-run-icon " + a.status}>
                    <Sparkles size={20} />
                  </span>
                  <div>
                    <h3>
                      {data.projects.find((p) => p.id === a.projectId)?.title ||
                        "Проект"}
                    </h3>
                    <p>
                      {date(a.createdAt)} ·{" "}
                      {a.result?.mode === "demo"
                        ? "Демонстрационный отчёт"
                        : a.result?.mode === "ai-code"
                          ? "ИИ-аудит кода"
                          : a.result?.mode === "ai-assisted"
                            ? "Статические факты + ИИ"
                            : "Статический анализ"}
                    </p>
                    {a.error && (
                      <small className="review-reason">{a.error}</small>
                    )}
                  </div>
                  <span className="audit-run-status">
                    {
                      {
                        queued: "В очереди",
                        running: "Выполняется",
                        completed: "Готов",
                        failed: "Ошибка",
                      }[a.status]
                    }
                  </span>
                  {a.result && (
                    <Button
                      variant="secondary small"
                      onClick={() => setReport(a)}
                    >
                      Открыть <ArrowUpRight size={14} />
                    </Button>
                  )}
                </div>
              ))}
            </div>
          ) : (
            <Empty
              title="Пока без аудитов"
              description="Запустите проверку в редакторе проекта — и отчёт появится здесь."
            />
          )}
        </div>
      ) : (
        <div className="workspace-panel">
          <div className="panel-heading">
            <h2>Уведомления</h2>
            <button
              className="text-button"
              onClick={() => void post("/notifications/read").then(load)}
            >
              Прочитать все
            </button>
          </div>
          {data.notifications.length ? (
            <div className="notification-list">
              {data.notifications.map((n) => (
                <Link to={n.link} key={n.id}>
                  <span className={!n.read ? "new" : ""}>
                    <Bell size={18} />
                  </span>
                  <div>
                    <strong>{n.text}</strong>
                    <small>{date(n.createdAt)}</small>
                  </div>
                  <ArrowUpRight size={16} />
                </Link>
              ))}
            </div>
          ) : (
            <Empty
              title="Пока всё спокойно"
              description="Здесь появятся результаты модерации, аудитов и новые сообщения."
            />
          )}
        </div>
      )}
      {data && <Pagination page={page} more={more} onChange={setPage} />}
      {report?.result && (
        <Modal
          title="Отчёт по проекту"
          wide
          onClose={() => setReport(undefined)}
        >
          <AuditReport report={report.result} />
        </Modal>
      )}
    </div>
  );
}
