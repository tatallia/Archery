import { Routes } from '@angular/router';
import { Login } from './pages/login/login';
import { Setup } from './pages/setup/setup';
export const routes: Routes = [
  { path: '', redirectTo: 'auth', pathMatch: 'full' },
  { path: 'auth', component: Login },
  { path: 'setup', component: Setup },
];