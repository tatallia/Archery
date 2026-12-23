import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map, switchMap } from 'rxjs';

export interface RegisterData {
  firstName: string;
  lastName: string;
  email: string;
  password: string;
}

export interface LoginData {
  email: string;
  password: string;
}

export interface User {
  id: number;
  email: string;
  firstName: string;
  lastName: string;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private http = inject(HttpClient);
  private readonly apiUrl = '/api/auth';

  getCsrfToken(): Observable<string> {
    return this.http
      .get<{ requestToken: string }>(`${this.apiUrl}/csrf`)
      .pipe(map((response) => response.requestToken));
  }

  getCurrentUser(): Observable<User> {
    return this.http.get<User>(`${this.apiUrl}/me`);
  }

  register(data: RegisterData): Observable<User> {
    return this.getCsrfToken().pipe(
      switchMap((token) =>
        this.http.post<User>(`${this.apiUrl}/register`, data, {
          headers: { RequestVerificationToken: token },
        })
      )
    );
  }

  login(data: LoginData): Observable<User> {
    return this.getCsrfToken().pipe(
      switchMap((token) =>
        this.http.post<User>(`${this.apiUrl}/login`, data, {
          headers: { RequestVerificationToken: token },
        })
      )
    );
  }
}