import { Utilisateur } from '../models/utilisateur.model';

export type AuthUser = Utilisateur;

export interface LoginRequest {
  login: string;
  mdp: string;
}

export interface LoginResponse {
  token: string;
  user: Utilisateur;
  bloquer?: string;
  unauthorized?: string;
}
