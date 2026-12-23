import { Component, inject } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService, LoginData, RegisterData } from '../../services/auth';
@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class Login {

  isLogin = true;
  private router = inject(Router);
  private authService = inject(AuthService);
  errorMessage: string | null = null;
  loginForm = new FormGroup({
    email: new FormControl('', [Validators.required, Validators.email]),
    password: new FormControl('', [Validators.required]),
  });

  registerForm = new FormGroup({
    firstName: new FormControl('', [Validators.required]),
    lastName: new FormControl('', [Validators.required]),
    email: new FormControl('', [Validators.required, Validators.email]),
    password: new FormControl('', [Validators.required, Validators.minLength(6)]),
  });

  onLogin() {
    if (this.loginForm.invalid) {
      return;
    }

    this.authService.login(this.loginForm.value as LoginData).subscribe({
      next: () => this.router.navigate(['/setup']),
      error: () => (this.errorMessage = 'E-Mail oder Passwort falsch.'),
    });
  }

  onRegister() {
    if (this.registerForm.invalid) {
      return;
    }

    this.authService.register(this.registerForm.value as RegisterData).subscribe({
      next: () => {
        this.errorMessage = '';
        this.isLogin = true;
      },
      error: () => (this.errorMessage = 'Registrierung fehlgeschlagen.'),
    });
  }

  playAsGuest() {
    this.router.navigate(['/setup']);
  }
}
