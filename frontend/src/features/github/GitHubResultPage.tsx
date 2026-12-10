import { Github } from "lucide-react";
import { Link, useSearchParams } from "react-router-dom";
import { useApp } from "../../app/AppContext";
import { Button } from "../../shared/ui/Button";
import { ErrorBox } from "../../shared/ui/Feedback";

export function GitHubResultPage() {
  const [params] = useSearchParams();
  const { session, auth } = useApp();
  return (
    <div className="container profile-page">
      <section className="form-section">
        <h1>Подключение GitHub</h1>
        <ErrorBox>
          {params.get("error") ||
            "Подключение не завершено. Начните его заново."}
        </ErrorBox>
        {session.githubConfigured && (
          <a className="button dark" href="/api/github/start">
            <Github size={17} />
            Повторить подключение
          </a>
        )}
        {session.user ? (
          <Link className="button secondary" to="/profile">
            Вернуться в профиль
          </Link>
        ) : (
          <Button variant="secondary" onClick={() => auth()}>
            Войти в Anybyte
          </Button>
        )}
      </section>
    </div>
  );
}
