import { ChangeEvent, FormEvent, useEffect, useState } from 'react';
import api from '../api';
import { useAuth } from '../auth/AuthContext';
import { AuthResponse } from '../auth/tipos';
import Avatar from '../components/Avatar';
import BotoesSociais from '../components/BotoesSociais';
import CamposDadosPessoais, { DADOS_PESSOAIS_VAZIOS, DadosPessoais } from '../components/CamposDadosPessoais';
import LayoutAutenticacao from '../components/LayoutAutenticacao';
import { Estilos } from '../tema';
import { mensagemDeErro } from '../utils/erros';
import { prepararFoto } from '../utils/imagem';
import { somenteDigitos, validarDadosPessoais, validarSenha } from '../utils/validacoes';

interface Props {
  estilos: Estilos;
  modoEscuro: boolean;
  setModoEscuro: (v: boolean) => void;
  irParaLogin: () => void;
}

export default function Cadastro({ estilos, modoEscuro, setModoEscuro, irParaLogin }: Props) {
  const { processarResposta } = useAuth();
  const [dados, setDados] = useState<DadosPessoais>(DADOS_PESSOAIS_VAZIOS);
  const [email, setEmail] = useState('');
  const [senha, setSenha] = useState('');
  const [confirmacao, setConfirmacao] = useState('');
  const [foto, setFoto] = useState<File | null>(null);
  const [previa, setPrevia] = useState<string | null>(null);
  const [erro, setErro] = useState<string | null>(null);
  const [carregando, setCarregando] = useState(false);

  useEffect(() => () => { if (previa) URL.revokeObjectURL(previa); }, [previa]);

  const escolherFoto = async (e: ChangeEvent<HTMLInputElement>) => {
    const arquivo = e.target.files?.[0];
    e.target.value = '';
    if (!arquivo) return;
    try {
      const limpa = await prepararFoto(arquivo); // sem EXIF/GPS
      setErro(null);
      setFoto(limpa);
      setPrevia(URL.createObjectURL(limpa));
    } catch (err: any) {
      setErro(err.message);
    }
  };

  const cadastrar = async (e: FormEvent) => {
    e.preventDefault();
    const problema = validarDadosPessoais(dados)
      ?? (!/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(email.trim()) ? 'Informe um e-mail válido.' : null)
      ?? validarSenha(senha)
      ?? (senha !== confirmacao ? 'A confirmação de senha não confere.' : null);
    if (problema) {
      setErro(problema);
      return;
    }

    setErro(null);
    setCarregando(true);
    try {
      const r = await api.post<AuthResponse>('/Auth/registrar', {
        nomeCompleto: dados.nomeCompleto.trim(),
        email: email.trim(),
        senha,
        confirmacaoSenha: confirmacao,
        cpf: somenteDigitos(dados.cpf),
        rg: dados.rg,
        telefone: somenteDigitos(dados.telefone),
        dataNascimento: dados.dataNascimento,
      });

      // Conta criada: a sessão (cookie httpOnly) já está ativa e é usada para enviar a foto
      let resposta = r.data;
      if (foto && resposta.usuario) {
        const form = new FormData();
        form.append('foto', foto);
        try {
          const rf = await api.post('/Usuarios/me/foto', form);
          resposta = { ...resposta, usuario: rf.data };
        } catch {
          alert('Conta criada, mas não foi possível enviar a foto. Tente novamente pelo seu perfil.');
        }
      }
      processarResposta(resposta);
    } catch (err) {
      setErro(mensagemDeErro(err, 'Não foi possível criar a conta.'));
    } finally {
      setCarregando(false);
    }
  };

  return (
    <LayoutAutenticacao estilos={estilos} modoEscuro={modoEscuro} setModoEscuro={setModoEscuro}
      titulo="Criar conta" subtitulo="Cadastro permitido somente para maiores de 18 anos">
      <BotoesSociais estilos={estilos} modoEscuro={modoEscuro} onErro={setErro} />
      <div style={estilos.divisor}><hr style={{ flex: 1 }} />ou cadastre-se com e-mail<hr style={{ flex: 1 }} /></div>

      <form onSubmit={cadastrar} style={estilos.formularioVertical} noValidate>
        {erro && <div role="alert" style={estilos.alertaErro}>{erro}</div>}

        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'center', gap: '12px', flexWrap: 'wrap' }}>
          <Avatar nome={dados.nomeCompleto || '?'} url={previa} tamanho={64} />
          <label style={{ ...estilos.botao, ...estilos.botaoSecundario }}>
            {foto ? 'Trocar foto' : 'Adicionar foto de perfil'}
            <input type="file" accept="image/jpeg,image/png,image/webp" hidden onChange={escolherFoto}
              disabled={carregando} />
          </label>
          {foto && (
            <button type="button" style={estilos.link} onClick={() => { setFoto(null); setPrevia(null); }}>
              Remover
            </button>
          )}
        </div>

        <CamposDadosPessoais estilos={estilos} dados={dados} onChange={setDados} desabilitado={carregando} />

        <label style={estilos.rotulo}>
          E-mail
          <input style={estilos.campo} type="email" value={email} autoComplete="email" required
            disabled={carregando} onChange={(e) => setEmail(e.target.value)} />
        </label>
        <label style={estilos.rotulo}>
          Senha
          <input style={estilos.campo} type="password" value={senha} autoComplete="new-password" required
            minLength={8} disabled={carregando} onChange={(e) => setSenha(e.target.value)} />
        </label>
        <label style={estilos.rotulo}>
          Confirmar senha
          <input style={estilos.campo} type="password" value={confirmacao} autoComplete="new-password" required
            disabled={carregando} onChange={(e) => setConfirmacao(e.target.value)} />
        </label>
        <p style={{ ...estilos.textoSuave, margin: 0 }}>
          Mínimo de 8 caracteres, com letra maiúscula, minúscula, número e caractere especial.
        </p>

        <button type="submit" disabled={carregando} style={{ ...estilos.botao, ...estilos.botaoSucesso }}>
          {carregando ? 'Criando conta...' : 'Criar conta'}
        </button>
      </form>

      <p style={{ textAlign: 'center', marginBottom: 0 }}>
        Já tem conta?{' '}
        <button type="button" style={estilos.link} onClick={irParaLogin}>Entrar</button>
      </p>
    </LayoutAutenticacao>
  );
}
