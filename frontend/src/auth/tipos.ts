export interface Usuario {
  id: number;
  nomeCompleto: string;
  email: string;
  cpf: string;
  rg: string;
  telefone: string;
  dataNascimento: string;
  fotoUrl: string | null;
  doisFatoresAtivo: boolean;
  possuiSenha: boolean;
  vinculadoGoogle: boolean;
  vinculadoMicrosoft: boolean;
}

/** Resposta dos endpoints de login/cadastro (apenas um cenário vem preenchido). */
export interface AuthResponse {
  token?: string | null;
  expiraEm?: string | null;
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
