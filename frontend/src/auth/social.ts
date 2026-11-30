import { PublicClientApplication } from '@azure/msal-browser';

export const GOOGLE_CLIENT_ID = process.env.REACT_APP_GOOGLE_CLIENT_ID || '';
export const MICROSOFT_CLIENT_ID = process.env.REACT_APP_MICROSOFT_CLIENT_ID || '';
const MICROSOFT_TENANT = process.env.REACT_APP_MICROSOFT_TENANT || 'consumers';

declare global {
  interface Window {
    google?: any;
  }
}

let scriptGoogle: Promise<void> | null = null;

/** Carrega o Google Identity Services (botão "Fazer login com o Google"). */
export function carregarGoogle(): Promise<void> {
  if (window.google?.accounts?.id) return Promise.resolve();
  if (!scriptGoogle) {
    scriptGoogle = new Promise((resolve, reject) => {
      const s = document.createElement('script');
      s.src = 'https://accounts.google.com/gsi/client';
      s.async = true;
      s.onload = () => resolve();
      s.onerror = () => {
        scriptGoogle = null;
        reject(new Error('Não foi possível carregar o login do Google.'));
      };
      document.head.appendChild(s);
    });
  }
  return scriptGoogle;
}

let msal: PublicClientApplication | null = null;

/**
 * Abre o popup da Microsoft (contas Hotmail, Outlook.com e Live) e devolve o ID token.
 * O redirectUri (/redirect.html) precisa estar cadastrado no registro do aplicativo no Azure.
 */
export async function loginMicrosoft(): Promise<string> {
  if (!msal) {
    msal = new PublicClientApplication({
      auth: {
        clientId: MICROSOFT_CLIENT_ID,
        authority: `https://login.microsoftonline.com/${MICROSOFT_TENANT}`,
        redirectUri: `${window.location.origin}/redirect.html`,
      },
      cache: { cacheLocation: 'sessionStorage' },
    });
    await msal.initialize();
  }
  const resultado = await msal.loginPopup({
    scopes: ['openid', 'profile', 'email'],
    prompt: 'select_account',
  });
  return resultado.idToken;
}
