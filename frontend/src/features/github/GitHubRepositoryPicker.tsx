import { ExternalLink, RefreshCw } from "lucide-react";
import { useCallback, useEffect, useId, useRef, useState } from "react";
import { useApp } from "../../app/AppContext";
import { api } from "../../shared/api/client";
import { ErrorBox } from "../../shared/ui/Feedback";
import { githubRepositoryUrl } from "./github";

type Repository = { name: string; private: boolean };

type Props = {
  value: string;
  onChange: (url: string) => void;
  disabled?: boolean;
};

export function GitHubRepositoryPicker({
  value,
  onChange,
  disabled = false,
}: Props) {
  const { session } = useApp();
  const enabled =
    session.githubConfigured &&
    !!session.user?.githubLinked &&
    !session.user.demoGitHub;
  const userId = session.user?.id;
  const inputId = useId();
  const [repositories, setRepositories] = useState<Repository[]>([]);
  const [installationUrl, setInstallationUrl] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [loaded, setLoaded] = useState(false);
  const [error, setError] = useState("");
  const active = useRef<AbortController | null>(null);
  const lastLoaded = useRef(0);
  const hasLoaded = useRef(false);
  const foreground = useRef(false);

  const load = useCallback(
    async (background = false) => {
      if (!enabled) return;
      if (active.current) {
        // A manual refresh can show progress for an already running background request.
        if (!background) {
          foreground.current = true;
          setLoading(true);
          setError("");
        }
        return;
      }
      const controller = new AbortController();
      active.current = controller;
      foreground.current = !background || !hasLoaded.current;
      if (foreground.current) {
        setLoading(true);
        setError("");
      }
      try {
        const [connection, repos] = await Promise.all([
          api<{ installationUrl: string | null }>("/github/connection", {
            signal: controller.signal,
          }),
          api<Repository[]>("/github/repositories", {
            signal: controller.signal,
          }),
        ]);
        if (controller.signal.aborted) return;
        setInstallationUrl(connection.installationUrl);
        setRepositories(repos);
        setLoaded(true);
        hasLoaded.current = true;
        setError("");
        lastLoaded.current = Date.now();
      } catch (e) {
        if (!controller.signal.aborted && foreground.current)
          setError((e as Error).message);
      } finally {
        if (active.current === controller) {
          active.current = null;
          foreground.current = false;
          if (!controller.signal.aborted) setLoading(false);
        }
      }
    },
    [enabled, userId],
  );

  useEffect(() => {
    setRepositories([]);
    setLoaded(false);
    hasLoaded.current = false;
    lastLoaded.current = 0;
    void load();
    // Refresh after returning from GitHub, including changes made in another tab.
    const onReturn = (event: Event) => {
      if (
        document.visibilityState === "visible" &&
        (event.type === "visibilitychange" ||
          Date.now() - lastLoaded.current > 1_000)
      )
        void load(true);
    };
    window.addEventListener("focus", onReturn);
    document.addEventListener("visibilitychange", onReturn);
    return () => {
      active.current?.abort();
      active.current = null;
      window.removeEventListener("focus", onReturn);
      document.removeEventListener("visibilitychange", onReturn);
    };
  }, [load]);

  if (!enabled) return null;
  const selectedUrl = githubRepositoryUrl(value);
  const selectedOutsideList =
    selectedUrl &&
    !repositories.some(
      (repo) => githubRepositoryUrl(repo.name) === selectedUrl,
    );
  return (
    <div className="github-repository-picker">
      <label htmlFor={inputId}>Доступные репозитории</label>
      <select
        id={inputId}
        value={selectedUrl}
        disabled={disabled || loading}
        onChange={(e) => onChange(e.target.value)}
      >
        <option value="">
          {loading ? "Загружаем репозитории…" : "Выберите репозиторий"}
        </option>
        {selectedOutsideList && (
          <option value={selectedUrl}>{selectedUrl} · текущий выбор</option>
        )}
        {repositories.map((repo) => {
          const url = githubRepositoryUrl(repo.name);
          return (
            <option key={repo.name} value={url}>
              {repo.private ? "🔒 " : ""}
              {url}
            </option>
          );
        })}
      </select>
      {loading && (
        <p className="hint" role="status">
          Получаем список из вашего GitHub…
        </p>
      )}
      {error && <ErrorBox>{error}</ErrorBox>}
      {loaded && !loading && !error && repositories.length === 0 && (
        <p className="notice">
          Нет доступных репозиториев с правом изменения кода. Разрешите доступ к
          нужному проекту в настройках GitHub App.
        </p>
      )}
      <div className="github-repository-actions">
        <button
          type="button"
          className="text-link"
          disabled={disabled || loading}
          onClick={() => void load()}
        >
          <RefreshCw size={14} />
          {loading ? "Загружаем…" : "Обновить список"}
        </button>
        {installationUrl && (
          <a
            className="text-link"
            href={installationUrl}
            target="_blank"
            rel="noopener noreferrer"
          >
            Управлять доступом в GitHub <ExternalLink size={14} />
          </a>
        )}
      </div>
      <p className="hint">
        Выбирайте уже доступный репозиторий в списке выше. Управление доступом
        откроется в отдельной вкладке GitHub.
      </p>
    </div>
  );
}
