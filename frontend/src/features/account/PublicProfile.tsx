import { Github } from "lucide-react";
import { useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import { useApp } from "../../app/AppContext";
import { api } from "../../shared/api/client";
import { date } from "../../shared/lib/format";
import { Avatar } from "../../shared/ui/Avatar";
import { Empty, ErrorBox, Loading } from "../../shared/ui/Feedback";
import { ProjectCard } from "../projects/components/ProjectCard";
import type { Project } from "../projects/types";
import type { User } from "./types";

export function PublicProfile() {
  const { id } = useParams();
  const { favorites, toggleFavorite } = useApp();
  const [user, setUser] = useState<User>(),
    [projects, setProjects] = useState<Project[]>([]),
    [error, setError] = useState("");
  useEffect(() => {
    Promise.all([api<User>("/users/" + id), api("/projects?seller=" + id)])
      .then(([u, p]) => {
        setUser(u);
        setProjects(p.items);
      })
      .catch((e) => setError(e.message));
  }, [id]);
  return (
    <div className="container public-profile">
      {error ? (
        <ErrorBox>{error}</ErrorBox>
      ) : !user ? (
        <Loading />
      ) : (
        <>
          <div className="public-profile-heading">
            <Avatar name={user.name} src={user.avatarUrl} size="large" />
            <div>
              <span className="section-kicker">АВТОР ПРОЕКТОВ</span>
              <h1>{user.name}</h1>
              <p>{user.bio}</p>
              <div className="public-profile-meta">
                {user.githubLogin && (
                  <span>
                    <Github size={16} />
                    {user.githubLogin}
                  </span>
                )}
                {user.contacts && <span>{user.contacts}</span>}
                <span>На платформе с {date(user.createdAt)}</span>
              </div>
            </div>
          </div>
          <div className="section-heading">
            <h2>
              Проекты автора{" "}
              <span className="count-label">{projects.length}</span>
            </h2>
          </div>
          {projects.length ? (
            <div className="project-grid">
              {projects.map((p) => (
                <ProjectCard
                  key={p.id}
                  project={p}
                  favorite={favorites.includes(p.id)}
                  onFavorite={toggleFavorite}
                />
              ))}
            </div>
          ) : (
            <Empty title="Пока без активных проектов" />
          )}
        </>
      )}
    </div>
  );
}
