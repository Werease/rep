export type Ban = { reason: string; startedAt?: string; until?: string };

export type User = {
  id: string;
  name: string;
  avatarUrl?: string | null;
  email?: string;
  bio: string;
  contacts: string;
  role?: string;
  githubLogin?: string;
  githubLinked?: boolean;
  demoGitHub?: boolean;
  createdAt?: string;
  blocked?: boolean;
  ban?: Ban;
  hasPassword?: boolean;
};

export type Session = {
  user: User | null;
  csrf: string;
  demo: boolean;
  githubConfigured: boolean;
  aiConfigured: boolean;
  emailSecurityEnabled?: boolean;
};
