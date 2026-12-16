import { Component, inject } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class Login {
  // true = Tab "Anmelden", false = Tab "Registrieren"
  isLogin = true;
  private router= inject(Router);
  // Beim Anmelden reicht E-Mail ODER Benutzername, deshalb nur "required"
  loginForm = new FormGroup({
    identifier: new FormControl('', [Validators.required]),
    password: new FormControl('', [Validators.required]),
  });

  registerForm = new FormGroup({
    username: new FormControl('', [Validators.required]),
    email: new FormControl('', [Validators.required, Validators.email]),
    password: new FormControl('', [Validators.required, Validators.minLength(6)]),
  });

  onLogin() {
    if (this.loginForm.invalid) {
      return;
    }
    const data = this.loginForm.value;
    console.log('Login with:', data);
    this.router.navigate(['/setup']);
    // Später: this.authService.login(data)
  }

  onRegister() {
    if (this.registerForm.invalid) {
      return;
    }
    const data = this.registerForm.value;
    console.log('Register with:', data);
    this.router.navigate(['/setup']);
    // Später: this.authService.register(data)
  }

  playAsGuest() {
  this.router.navigate(['/setup']);
  }
}