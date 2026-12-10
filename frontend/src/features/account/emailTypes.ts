export type EmailFlow = {
  requiresCode: true;
  purpose: string;
  maskedEmail?: string;
  expiresAt: string;
  emailRequired: boolean;
  sender: string;
};
