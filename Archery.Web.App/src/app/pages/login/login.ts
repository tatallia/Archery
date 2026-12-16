import { Component } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { AppCard } from '../../shared/card/card';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule, AppCard],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class Login {
  // true = Tab "Anmelden", false = Tab "Registrieren"
  isLogin = true;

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

  // "Demo-Zugang ausfüllen": trägt Beispieldaten in das Formular ein
  fillDemo() {
    this.loginForm.patchValue({
      identifier: 'anna.berger@artemis.at',
      password: 'demo1234',
    });
  }

  onLogin() {
    if (this.loginForm.invalid) {
      return;
    }
    const data = this.loginForm.value;
    console.log('Login with:', data);
    // Später: this.authService.login(data)
  }

  onRegister() {
    if (this.registerForm.invalid) {
      return;
    }
    const data = this.registerForm.value;
    console.log('Register with:', data);
    // Später: this.authService.register(data)
  }

  playAsGuest() {
    console.log('Start as guest');
    // Später: zur Spielseite navigieren
  }
}