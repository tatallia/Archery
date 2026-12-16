/* trunk-ignore-all(prettier) */
import { Component } from '@angular/core';
import { AppCard } from '../../shared/card/card';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';

const availableUserColors = ['#376651', '#4e8e71', '#174932', '#953c28', '#af4831', '#572419'];

@Component({
  imports: [ReactiveFormsModule, AppCard],
  selector: 'app-scorecard',
  styleUrl: './scorecard.css',
  templateUrl: './scorecard.html',
})
export class Scorecard {
  selectedPlayer: string | null = null;
  lastColorIndex = 0;
  protected players = new Array<string>();

  ngOnInit() {
    this.players.push('Celina', 'Vlada', 'Elias', 'Nataliia', 'Emilio', 'Leopold');
  }

  colorRandomizer(): string {
    this.lastColorIndex = this.lastColorIndex + 1 >= availableUserColors.length ? 0 : this.lastColorIndex + 1;
    return availableUserColors[this.lastColorIndex];
  }

  onPlayerClick(player: string) {
    this.selectedPlayer = this.selectedPlayer === player ? null : player;
  }
}
