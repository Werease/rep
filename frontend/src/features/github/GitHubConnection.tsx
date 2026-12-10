import {
  CheckCircle2,
  ExternalLink,
  Github,
  Lock,
  Shield,
  Unlink,
} from "lucide-react";
import { useEffect, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { useApp } from "../../app/AppContext";
import { api, post } from "../../shared/api/client";
import { Button } from "../../shared/ui/Button";
import { ErrorBox, Loading } from "../../shared/ui/Feedback";
import { GitHubRepositoryPicker } from "./GitHubRepositoryPicker";
import { githubRepositoryUrl } from "./github";

type Connection = {
  configured: boolean;
  linked: boolean;
  demo: boolean;
  login: string | null;
  installationUrl: string | null;
  canDisconnect: boolean;
};

export function GitHubConnection() {
  const { session, refresh, toast } = useApp();
  const [connection, setConnection] = useState<Connection>();
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const [confirmDisconnect, setConfirmDisconnect] = useState(false);
  const [params, setParams] = useSearchParams();
  const selectedRepository = githubRepositoryUrl(params.get("repository"));
  const userId = session.user?.id;
  const linked = session.user?.githubLinked;
  const demo = session.user?.demoGitHub;

  useEffect(() => {
    const controller = new AbortController();
    api<Connection>("/github/connection", { signal: controller.signal })
      .then((value) => {
        setConnection(value);
        setError("");
      })
      .catch((e: Error) => {
        if (!controller.signal.aborted) setError(e.message);
      });
    return () => controller.abort();
  }, [userId, linked, demo]);

  async function changeConnection(disconnect: boolean) {
    setBusy(true);
    setError("");
    try {
      if (disconnect)
        await api<void>("/github/connection", { method: "DELETE" });
      else await post("/github/demo-link");
      setConfirmDisconnect(false);
      await refresh();
      setConnection(await api<Connection>("/github/connection"));
      toast(
        disconnect
          ? "GitHub отключён от Anybyte"
          : "Добавлена демонстрационная привязка",
      );
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <section
      className="form-section github-section"
      aria-labelledby="github-heading"
    >
      <div className="github-section-heading">
        <Github size={29} />
        <div>
          <h2 id="github-heading">GitHub для продавцов</h2>
          <p>Для покупки аккаунт GitHub не требуется.</p>
        </div>
        {linked && (
          <CheckCircle2 size={22} className="green" aria-label="Подключён" />
        )}
      </div>
      {error && <ErrorBox>{error}</ErrorBox>}
      {params.get("github") === "connected" && linked && !demo && (
        <p className="connected-source" role="status">
          GitHub успешно привязан к вашему аккаунту.
        </p>
      )}
      {!connection ? (
        !error && <Loading />
      ) : (
        <>
          {connection.linked ? (
            <div className="connected-source">
              <Github size={17} />
              <span>
                @{connection.login} ·{" "}
                {connection.demo ? "демонстрационная привязка" : "подключён"}
              </span>
            </div>
          ) : (
            <p className="muted">
              Привяжите GitHub, чтобы продавать проекты. Вы сами выбираете
              репозитории, доступные приложению.
            </p>
          )}
          {connection.configured ? (
            <a className="button dark" href="/api/github/start">
              <Github size={17} />
              {connection.linked && !connection.demo
                ? "Обновить доступ GitHub"
                : "Привязать GitHub"}
            </a>
          ) : (
            <div className="notice">
              <Shield size={18} />
              <p>
                Администратору нужно настроить GitHub App на сервере.
                Инструкция: documentation/github-setup.md.
              </p>
            </div>
          )}
          {connection.linked && !connection.demo && connection.configured ? (
            <div className="github-profile-repositories">
              <h3>Мои репозитории</h3>
              <GitHubRepositoryPicker
                value={selectedRepository}
                onChange={(url) => {
                  setParams(
                    (current) => {
                      const next = new URLSearchParams(current);
                      if (url) next.set("repository", url);
                      else next.delete("repository");
                      return next;
                    },
                    { replace: true },
                  );
                }}
                disabled={busy}
              />
              {selectedRepository && (
                <Link
                  className="button secondary"
                  to={
                    "/projects/new?" +
                    new URLSearchParams({ repository: selectedRepository })
                  }
                >
                  Создать объявление с этим репозиторием
                </Link>
              )}
            </div>
          ) : (
            connection.installationUrl && (
              <a
                className="button secondary"
                href={connection.installationUrl}
                target="_blank"
                rel="noopener noreferrer"
              >
                <ExternalLink size={16} />
                Управлять доступом в GitHub
              </a>
            )
          )}
          <p className="hint">
            Доступ к приватному коду предоставляется в настройках GitHub App.
            Разрешённые репозитории загружаются автоматически при открытии
            страницы и после возвращения из GitHub.
          </p>
          {session.demo && (!connection.linked || connection.demo) && (
            <Button
              variant="secondary"
              disabled={busy || connection.demo}
              onClick={() => void changeConnection(false)}
            >
              {connection.demo
                ? "Используется демо-привязка"
                : "Попробовать демо-привязку"}
            </Button>
          )}
          {connection.linked &&
            connection.canDisconnect &&
            (confirmDisconnect ? (
              <div className="notice github-disconnect">
                <p>
                  Отключить GitHub от Anybyte? Доступ к репозиториям и новым
                  аудитам остановится. Разрешение приложения в GitHub можно
                  отозвать в Settings → Applications.
                </p>
                <Button
                  variant="secondary"
                  disabled={busy}
                  onClick={() => void changeConnection(true)}
                >
                  {busy ? "Отключаем…" : "Подтвердить отключение"}
                </Button>
                <button
                  type="button"
                  className="text-link"
                  disabled={busy}
                  onClick={() => setConfirmDisconnect(false)}
                >
                  Отмена
                </button>
              </div>
            ) : (
              <Button
                variant="secondary"
                onClick={() => setConfirmDisconnect(true)}
              >
                <Unlink size={16} />
                Отключить GitHub
              </Button>
            ))}
          {connection.linked && !connection.canDisconnect && (
            <p className="hint">
              GitHub — единственный способ входа в этот аккаунт, поэтому
              отключение недоступно.
            </p>
          )}
        </>
      )}
      <p className="hint">
        <Lock size={13} />
        Токены зашифрованы на сервере. Исходный код приватных проектов не
        публикуется.
      </p>
    </section>
  );
}
