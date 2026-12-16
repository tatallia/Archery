import { Component, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
@Component({
  imports: [RouterOutlet],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  protected readonly title = signal('artemis');
  private router = inject(Router);

  get showNavbar() {
    const url = this.router.url.split('?')[0];
    return url !== '/' && url !== '/auth';
  }
}
