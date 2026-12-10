import type { User } from "../account/types";

export type Notification = {
  id: string;
  text: string;
  link: string;
  read: boolean;
  createdAt: string;
};

export type Chat = {
  id: string;
  buyerId: string;
  sellerId: string;
  projectId?: string;
  support: boolean;
  subject: string;
  status: string;
  updatedAt: string;
  other: User;
  project?: { id: string; title: string; price: number; cover: string };
  last?: string;
  unread: number;
  blocked: boolean;
};

export type Message = {
  id: string;
  conversationId: string;
  senderId: string;
  text: string;
  offer?: number;
  accepted: boolean;
  createdAt: string;
  readAt?: string;
};
