export interface Usuario {
  id: number;
  nomeCompleto: string;
  email: string;
  /** Mascarado pela API (ex.: ***.982.247-**). */
  cpf: string;
  /** Mascarado pela API (ex.: *****78X). */
  rg: string;
  telefone: string;
  dataNascimento: string;
  fotoUrl: string | null;
  doisFatoresAtivo: boolean;
  possuiSenha: boolean;
  vinculadoGoogle: boolean;
  vinculadoMicrosoft: boolean;
  administrador: boolean;
}

/** Resposta dos endpoints de login/cadastro. O token de sessão vem em cookie httpOnly, nunca no corpo. */
export interface AuthResponse {
  usuario?: Usuario | null;
  requerDoisFatores?: boolean;
  tokenTemporario?: string | null;
  requerCadastro?: boolean;
  tokenCadastro?: string | null;
  nomeSugerido?: string | null;
  emailSocial?: string | null;
}

export interface CadastroSocialPendente {
  tokenCadastro: string;
  nomeSugerido: string;
  email: string;
}
