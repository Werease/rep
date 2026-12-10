import {
  ArrowRight,
  ArrowUpRight,
  Check,
  CheckCircle2,
  ChevronRight,
  Code2,
  ExternalLink,
  Github,
  ImagePlus,
  Lock,
  Plus,
  Save,
  Send,
  ShieldCheck,
  Sparkles,
  Upload,
  X,
} from "lucide-react";
import { useEffect, useState } from "react";
import {
  Link,
  useNavigate,
  useParams,
  useSearchParams,
} from "react-router-dom";
import { useApp } from "../../app/AppContext";
import { api, post, put, upload } from "../../shared/api/client";
import { Button } from "../../shared/ui/Button";
import { Empty, ErrorBox, Loading } from "../../shared/ui/Feedback";
import type { Audit } from "../audits/types";
import { GitHubRepositoryPicker } from "../github/GitHubRepositoryPicker";
import { githubRepositoryUrl } from "../github/github";
import { LanguageBar } from "./components/LanguageBar";
import { ProductArt } from "./components/ProductArt";
import { Status } from "./components/Status";
import { categories, stages } from "./constants";
import type { Project } from "./types";

type ListingForm = {
  title: string;
  tagline: string;
  description: string;
  price: number;
  category: string;
  stage: string;
  assets: string[];
  license: string;
  dependencies: string;
  rightsConfirmed: boolean;
  cover: string;
  screenshots: string[];
  demoUrl: string;
};

const defaults: ListingForm = {
  title: "",
  tagline: "",
  description: "",
  price: 0,
  category: "SaaS",
  stage: "MVP",
  assets: ["Исходный код", "Документация"],
  license: "Передача прав по отдельному договору",
  dependencies: "Укажите сторонние сервисы и лицензии зависимостей",
  rightsConfirmed: false,
  cover: "orbit",
  screenshots: [],
  demoUrl: "",
};

export function Editor() {
  const { id } = useParams();
  const { session, version, toast } = useApp();
  const nav = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();
  const requestedRepository = githubRepositoryUrl(
    searchParams.get("repository"),
  );
  const [p, setP] = useState<Project>(),
    [form, setForm] = useState<ListingForm>(defaults),
    [repo, setRepo] = useState(requestedRepository),
    [busy, setBusy] = useState(""),
    [error, setError] = useState(""),
    [sourceTab, setSourceTab] = useState("github"),
    [aiConsent, setAiConsent] = useState(false),
    [audit, setAudit] = useState<Audit>(),
    [loading, setLoading] = useState(!!id);
  const change = <K extends keyof ListingForm>(key: K, value: ListingForm[K]) =>
    setForm((f) => ({ ...f, [key]: value }));
  const selectRepository = (url: string) => {
    setRepo(url);
    setSearchParams(
      (current) => {
        const next = new URLSearchParams(current);
        if (url) next.set("repository", url);
        else next.delete("repository");
        return next;
      },
      { replace: true },
    );
  };
  useEffect(() => {
    if (id && p?.id !== id) {
      const controller = new AbortController();
      setLoading(true);
      api<Project>("/projects/" + id, { signal: controller.signal })
        .then((project) => {
          if (controller.signal.aborted) return;
          if (project.sellerId !== session.user?.id)
            throw new Error("Редактировать проект может только владелец");
          setP(project);
          setForm({
            title: project.title,
            tagline: project.tagline,
            description: project.description,
            price: project.price,
            category: project.category,
            stage: project.stage,
            assets: project.assets,
            license: project.license,
            dependencies: project.dependencies,
            rightsConfirmed: project.rightsConfirmed,
            cover: project.cover,
            screenshots: project.screenshots,
            demoUrl: project.demoUrl || "",
          });
          setRepo(
            requestedRepository || githubRepositoryUrl(project.repository),
          );
          setSourceTab(project.source === "zip" ? "zip" : "github");
          setLoading(false);
        })
        .catch((e) => {
          if (!controller.signal.aborted) {
            setError(e.message);
            setLoading(false);
          }
        });
      return () => controller.abort();
    }
  }, [id, p?.id, session.user?.id, requestedRepository]);
  useEffect(() => {
    if (p?.id)
      api("/dashboard")
        .then((d) =>
          setAudit(d.audits.find((a: Audit) => a.projectId === p.id)),
        )
        .catch(() => {});
  }, [p?.id, version]);
  async function ensureDraft() {
    if (p) return p;
    const draft = await post<Project>("/projects", {
      ...form,
      title:
        form.title ||
        (sourceTab === "github" && githubRepositoryUrl(repo)
          ? repo.split("/").filter(Boolean).pop()
          : "Новый проект"),
      tagline: form.tagline || "Описание нового программного проекта",
      description:
        form.description ||
        "Черновик объявления. Описание проекта будет заполнено автором перед отправкой на модерацию.",
      price: form.price || 1,
    });
    setP(draft);
    return draft;
  }
  async function action(key: string, fn: () => Promise<void>) {
    setBusy(key);
    setError("");
    try {
      await fn();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy("");
    }
  }
  const sourceUpdate = (project: Project) => {
    setP(project);
    setRepo(githubRepositoryUrl(project.repository));
    nav("/projects/" + project.id + "/edit", { replace: true });
    toast("Источник подключён. Языки и стек обновлены.");
  };
  const save = async (submit: boolean) => {
    await action(submit ? "submit" : "save", async () => {
      const project = p
        ? await put<Project>("/projects/" + p.id, form)
        : await post<Project>("/projects", form);
      setP(project);
      if (submit) {
        await post("/projects/" + project.id + "/submit");
        toast("Проект отправлен на ручную модерацию");
        nav("/dashboard");
      } else {
        toast("Черновик сохранён");
        if (!id) nav("/projects/" + project.id + "/edit", { replace: true });
      }
    });
  };
  if (loading) return <Loading />;
  if (!session.user?.githubLinked)
    return (
      <div className="container editor-page">
        <Empty
          title="Свяжем код с его автором"
          description="Чтобы продавать проекты, привяжите GitHub в профиле. Покупателям привязка не нужна."
        >
          <Link className="button" to="/profile">
            <Github size={18} />
            Перейти в профиль
          </Link>
        </Empty>
      </div>
    );
  return (
    <div className="container editor-page">
      <div className="breadcrumbs">
        <Link to="/dashboard">Мои проекты</Link>
        <ChevronRight size={13} />
        <span>{id ? "Редактирование" : "Новый проект"}</span>
      </div>
      <div className="page-heading">
        <div>
          <span className="section-kicker">ДАЙТЕ СВОЕМУ КОДУ НОВЫЙ СТАРТ</span>
          <h1>
            {id ? "История продолжается" : "Расскажите о проекте"}
            <span className="blue-dot">.</span>
          </h1>
          <p>Начните с исходников. Остальное — дело нескольких минут.</p>
        </div>
        {p && <Status status={p.status} />}
      </div>
      {error && <ErrorBox>{error}</ErrorBox>}
      {p?.status === "sold" && (
        <div className="notice">
          Проект продан. Сервер отклонит его редактирование.
        </div>
      )}
      <div className="editor-layout">
        <form
          id="listing-form"
          className="editor-form"
          onSubmit={(e) => {
            e.preventDefault();
            void save(false);
          }}
        >
          <section className="form-section" id="source">
            <div className="form-section-heading">
              <span>01</span>
              <div>
                <h2>Откуда начинается история</h2>
                <p>Ваш код останется приватным.</p>
              </div>
              <Lock size={20} />
            </div>
            <div className="segmented">
              <button
                type="button"
                className={sourceTab === "github" ? "active" : ""}
                onClick={() => setSourceTab("github")}
              >
                <Github size={16} />
                GitHub-репозиторий
              </button>
              <button
                type="button"
                className={sourceTab === "zip" ? "active" : ""}
                onClick={() => setSourceTab("zip")}
              >
                <Upload size={16} />
                ZIP-архив
              </button>
            </div>
            {sourceTab === "github" ? (
              <>
                <label>
                  Ссылка на репозиторий
                  <div className="input-with-button">
                    <input
                      value={repo}
                      onChange={(e) => setRepo(e.target.value)}
                      onBlur={() => {
                        const url = githubRepositoryUrl(repo);
                        if (url) selectRepository(url);
                      }}
                      placeholder="https://github.com/you/project"
                    />
                    <Button
                      type="button"
                      variant="secondary"
                      disabled={!!busy || !repo}
                      onClick={() =>
                        void action("repo", async () => {
                          const draft = await ensureDraft();
                          sourceUpdate(
                            await post(
                              "/projects/" + draft.id + "/repository",
                              { repository: repo },
                            ),
                          );
                          if (!form.title)
                            change(
                              "title",
                              repo.split("/").filter(Boolean).pop() || "",
                            );
                        })
                      }
                    >
                      {busy === "repo" ? "Подключаем…" : "Подключить"}
                    </Button>
                  </div>
                </label>
                <p className="hint">
                  Для приватных репозиториев установите GitHub App только на
                  выбранные проекты с read-only доступом к Contents и Metadata.
                </p>
                <GitHubRepositoryPicker
                  value={repo}
                  onChange={selectRepository}
                  disabled={!!busy}
                />
                {session.demo && (
                  <div className="demo-source">
                    <span>
                      <Code2 size={16} />
                      Нет ключей? Попробуйте вымышленный источник.
                    </span>
                    <button
                      type="button"
                      disabled={!!busy}
                      onClick={() =>
                        void action("demo", async () => {
                          const draft = await ensureDraft();
                          sourceUpdate(
                            await post(
                              "/projects/" + draft.id + "/demo-source",
                            ),
                          );
                        })
                      }
                    >
                      Подключить демо <ArrowRight size={14} />
                    </button>
                  </div>
                )}
              </>
            ) : (
              <>
                <label className="file-drop">
                  <Upload size={28} />
                  <strong>
                    {busy === "archive"
                      ? "Проверяем архив…"
                      : "Выберите ZIP или перетащите сюда"}
                  </strong>
                  <span>До 20 МБ · распакованный объём до 100 МБ</span>
                  <input
                    type="file"
                    accept=".zip"
                    disabled={!!busy}
                    onChange={(e) => {
                      const file = e.target.files?.[0];
                      if (file)
                        void action("archive", async () => {
                          const draft = await ensureDraft();
                          sourceUpdate(
                            await upload(
                              "/projects/" + draft.id + "/archive",
                              file,
                            ),
                          );
                        });
                    }}
                  />
                </label>
                <div className="notice">
                  <ShieldCheck size={18} />
                  <p>
                    ZIP-объявления проходят ручную проверку модератором. Код не
                    исполняется; исходники не публикуются.
                  </p>
                </div>
              </>
            )}
            {p && p.source !== "none" && (
              <div className="connected-source">
                <CheckCircle2 size={19} />
                <div>
                  <strong>
                    {p.source === "demo" ? (
                      "Демонстрационный источник"
                    ) : p.source === "zip" ? (
                      "ZIP-архив подключён"
                    ) : (
                      <a
                        className="text-link repository-url"
                        href={githubRepositoryUrl(p.repository)}
                        target="_blank"
                        rel="noopener noreferrer"
                      >
                        {githubRepositoryUrl(p.repository)}{" "}
                        <ExternalLink size={15} />
                      </a>
                    )}
                  </strong>
                  <span>
                    {p.source === "demo"
                      ? "Стек и языки вымышлены"
                      : p.privateRepository
                        ? "Приватный доступ"
                        : "GitHub API"}
                    {p.commitSha && " · " + p.commitSha.slice(0, 8)}
                  </span>
                </div>
              </div>
            )}
            {p && (
              <>
                <div className="stack-tags">
                  {p.stack.map((s) => (
                    <span key={s}>{s}</span>
                  ))}
                </div>
                <LanguageBar languages={p.languages} full />
              </>
            )}
          </section>
          <section className="form-section" id="details">
            <div className="form-section-heading">
              <span>02</span>
              <div>
                <h2>Покажите потенциал</h2>
                <p>Что вы создали и для кого это полезно?</p>
              </div>
            </div>
            <label>
              Название проекта
              <input
                required
                minLength={3}
                maxLength={120}
                value={form.title}
                onChange={(e) => change("title", e.target.value)}
                placeholder="Например, Orbit Analytics"
              />
            </label>
            <label>
              Краткое описание
              <textarea
                required
                minLength={10}
                maxLength={300}
                rows={2}
                value={form.tagline}
                onChange={(e) => change("tagline", e.target.value)}
                placeholder="Суть проекта в одном-двух предложениях"
              />
              <small className="char-count">{form.tagline.length}/300</small>
            </label>
            <label>
              История и возможности
              <textarea
                required
                minLength={30}
                maxLength={20000}
                rows={7}
                value={form.description}
                onChange={(e) => change("description", e.target.value)}
                placeholder="Что умеет продукт? Почему продаёте? Что предстоит доработать?"
              />
            </label>
            <div className="form-row">
              <label>
                Категория
                <select
                  value={form.category}
                  onChange={(e) => change("category", e.target.value)}
                >
                  {categories.map((c) => (
                    <option key={c}>{c}</option>
                  ))}
                </select>
              </label>
              <label>
                Стадия готовности
                <select
                  value={form.stage}
                  onChange={(e) => change("stage", e.target.value)}
                >
                  {stages.map((s) => (
                    <option key={s}>{s}</option>
                  ))}
                </select>
              </label>
            </div>
            <div className="form-row">
              <label>
                Цена, ₽
                <input
                  required
                  type="number"
                  min={1}
                  max={100000000}
                  value={form.price || ""}
                  onChange={(e) => change("price", Number(e.target.value))}
                  placeholder="89 000"
                />
              </label>
              <label>
                Ссылка на демо <span className="optional">необязательно</span>
                <input
                  type="url"
                  pattern="https://.*"
                  value={form.demoUrl}
                  onChange={(e) => change("demoUrl", e.target.value)}
                  placeholder="https://your-project.app"
                />
              </label>
            </div>
          </section>
          <section className="form-section" id="visual">
            <div className="form-section-heading">
              <span>03</span>
              <div>
                <h2>Первое впечатление</h2>
                <p>Обложка и скриншоты помогают увидеть идею.</p>
              </div>
            </div>
            <div className="cover-picker">
              {[
                "orbit",
                "formly",
                "neuro",
                "flow",
                "shop",
                "commit",
                "pulse",
                "wander",
              ].map((kind) => (
                <button
                  type="button"
                  key={kind}
                  className={form.cover === kind ? "selected" : ""}
                  onClick={() => change("cover", kind)}
                  aria-label={"Обложка " + kind}
                >
                  <ProductArt kind={kind} />
                  {form.cover === kind && <Check size={14} />}
                </button>
              ))}
            </div>
            <div className="upload-actions">
              <label className="button secondary">
                <ImagePlus size={17} />
                Загрузить обложку
                <input
                  className="visually-hidden"
                  type="file"
                  accept="image/png,image/jpeg"
                  disabled={!!busy}
                  onChange={(e) => {
                    const file = e.target.files?.[0];
                    if (file)
                      void action("image", async () => {
                        const data = await upload("/media", file);
                        change("cover", data.url);
                      });
                  }}
                />
              </label>
              <label className="button secondary">
                <Plus size={17} />
                Добавить скриншот
                <input
                  className="visually-hidden"
                  type="file"
                  accept="image/png,image/jpeg"
                  disabled={!!busy || form.screenshots.length >= 8}
                  onChange={(e) => {
                    const file = e.target.files?.[0];
                    if (file)
                      void action("image", async () => {
                        const data = await upload("/media", file);
                        change("screenshots", [...form.screenshots, data.url]);
                      });
                  }}
                />
              </label>
            </div>
            <p className="hint">
              PNG или JPEG до 5 МБ. Изображения перекодируются, метаданные
              удаляются. До 8 скриншотов.
            </p>
            {form.cover.startsWith("/media/") && (
              <img
                className="uploaded-preview"
                src={form.cover}
                alt="Ваша обложка"
              />
            )}
            <div className="screenshot-uploads">
              {form.screenshots.map((url) => (
                <div key={url}>
                  <img src={url} alt="Скриншот" />
                  <button
                    type="button"
                    aria-label="Удалить скриншот"
                    onClick={() =>
                      change(
                        "screenshots",
                        form.screenshots.filter((s) => s !== url),
                      )
                    }
                  >
                    <X size={14} />
                  </button>
                </div>
              ))}
            </div>
          </section>
          <section className="form-section" id="assets">
            <div className="form-section-heading">
              <span>04</span>
              <div>
                <h2>Что вы передаёте</h2>
                <p>Прозрачные условия — основа хорошей сделки.</p>
              </div>
            </div>
            <div className="asset-checkboxes">
              {[
                "Исходный код",
                "Документация",
                "Домен",
                "Дизайн в Figma",
                "Инфраструктура",
                "Помощь с запуском",
                "База пользователей",
                "Бренд и контент",
              ].map((a) => (
                <label className="checkbox-label" key={a}>
                  <input
                    type="checkbox"
                    checked={form.assets.includes(a)}
                    onChange={() =>
                      change(
                        "assets",
                        form.assets.includes(a)
                          ? form.assets.filter((x) => x !== a)
                          : [...form.assets, a],
                      )
                    }
                  />
                  {a}
                </label>
              ))}
            </div>
            <label>
              Лицензия и условия передачи
              <textarea
                required
                maxLength={500}
                value={form.license}
                onChange={(e) => change("license", e.target.value)}
                rows={2}
              />
            </label>
            <label>
              Сторонние сервисы и зависимости
              <textarea
                required
                maxLength={3000}
                value={form.dependencies}
                onChange={(e) => change("dependencies", e.target.value)}
                rows={3}
              />
            </label>
            <label className="checkbox-label rights-check">
              <input
                type="checkbox"
                checked={form.rightsConfirmed}
                onChange={(e) => change("rightsConfirmed", e.target.checked)}
              />
              Я обладаю правом продажи и указал ограничения сторонних
              компонентов.
            </label>
          </section>
          <section className="form-section" id="audit">
            <div className="form-section-heading">
              <span>05</span>
              <div>
                <h2>Добавьте контекста с аудитом</h2>
                <p>Ревью кода с проблемами, строками и рекомендациями.</p>
              </div>
              <Sparkles size={21} />
            </div>
            <p className="muted">
              ИИ изучает содержимое исходников, ищет ошибки логики, риски
              безопасности, проблемы архитектуры и даёт рекомендации с указанием
              файлов и строк. Покрытие зависит от лимитов объёма; оно указано в
              отчёте. Код не выполняется. Без согласия доступна только проверка
              состава файлов.
            </p>
            <label className="checkbox-label">
              <input
                type="checkbox"
                checked={aiConsent}
                onChange={(e) => setAiConsent(e.target.checked)}
                disabled={!session.aiConfigured}
              />
              Разрешаю передать Selectel Token Factory фрагменты исходного кода
              и пути файлов для этого аудита, в том числе из приватного
              репозитория.
            </label>
            <p className="hint">
              Чувствительные файлы исключаются, обнаруженные секреты
              маскируются. Фильтр не гарантирует удаления всех секретов — перед
              запуском проверьте исходники. Полный отчёт приватен. Запросы к ИИ
              расходуют лимит API платформы.
            </p>
            {!session.aiConfigured && (
              <p className="hint">
                Selectel Token Factory не настроен. Доступен статический анализ;
                демо-источники получают вымышленный демо-отчёт.
              </p>
            )}
            <Button
              type="button"
              variant="secondary"
              disabled={
                !!busy ||
                !p ||
                p.source === "none" ||
                audit?.status === "queued" ||
                audit?.status === "running"
              }
              onClick={() =>
                void action("audit", async () => {
                  const data = await post("/projects/" + p!.id + "/audits", {
                    aiConsent,
                    sourceCodeConsent: aiConsent,
                    aiProvider: "Selectel",
                  });
                  setAudit({
                    id: data.id,
                    projectId: p!.id,
                    status: data.status,
                    createdAt: new Date().toISOString(),
                  });
                  toast("Аудит поставлен в очередь");
                  setAiConsent(false);
                })
              }
            >
              <Sparkles size={17} />
              {audit?.status === "running"
                ? "Анализируем…"
                : audit?.status === "queued"
                  ? "В очереди…"
                  : aiConsent
                    ? "Запустить ИИ-аудит кода"
                    : "Проверить состав файлов"}
            </Button>
            {audit?.status === "completed" && (
              <div className="connected-source">
                <CheckCircle2 size={18} />
                <span>
                  Аудит завершён ·{" "}
                  {audit.result?.mode === "demo"
                    ? "демонстрация"
                    : audit.result?.mode === "ai-code"
                      ? "ИИ-ревью кода"
                      : "статические факты"}
                </span>
                <Link to="/dashboard?tab=audits" className="text-link">
                  Отчёт <ArrowUpRight size={14} />
                </Link>
              </div>
            )}
            {audit?.error && <ErrorBox>{audit.error}</ErrorBox>}
          </section>
          <div className="editor-bottom">
            <Button type="submit" variant="secondary" disabled={!!busy}>
              <Save size={17} />
              {busy === "save" ? "Сохраняем…" : "Сохранить черновик"}
            </Button>
            <Button
              type="button"
              disabled={
                !!busy || !form.rightsConfirmed || !p || p.source === "none"
              }
              onClick={() => {
                const el = document.getElementById(
                  "listing-form",
                ) as HTMLFormElement;
                if (el.reportValidity()) void save(true);
              }}
            >
              <Send size={17} />
              {busy === "submit" ? "Отправляем…" : "На модерацию"}
            </Button>
          </div>
        </form>
        <aside className="editor-guide">
          <div>
            <span className="section-kicker">ВАШЕ ОБЪЯВЛЕНИЕ</span>
            {[
              ["source", "Источник кода"],
              ["details", "О проекте"],
              ["visual", "Обложка и скриншоты"],
              ["assets", "Активы и права"],
              ["audit", "Аудит"],
            ].map(([anchor, label], i) => (
              <a href={"#" + anchor} key={anchor}>
                <span>{String(i + 1).padStart(2, "0")}</span>
                {label}
                <ChevronRight size={14} />
              </a>
            ))}
          </div>
          <div className="editor-tip">
            <ShieldCheck />
            <h3>Хорошие сделки начинаются с честности</h3>
            <p>
              Расскажите о недоработках, платных сервисах и ограничениях.
              Покупатель оценит прозрачность.
            </p>
          </div>
          {p && (
            <Link to={"/projects/" + p.id} className="text-link">
              Предпросмотр <ArrowUpRight size={15} />
            </Link>
          )}
        </aside>
      </div>
    </div>
  );
}
