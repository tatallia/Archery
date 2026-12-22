/* trunk-ignore-all(prettier) */
import { Component, ElementRef, Input, ViewChild } from '@angular/core';
import { AppCard } from '../../shared/card/card';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';

const SCORES_FOR_ARROW: Array<number[]> = [[20, 18, 16], [14, 12, 10], [8, 6, 4]];
const availableUserColors = ['#376651', '#4e8e71', '#174932', '#953c28', '#af4831', '#572419'];

@Component({
  imports: [ReactiveFormsModule, AppCard],
  selector: 'app-scorecard',
  styleUrl: './scorecard.css',
  templateUrl: './scorecard.html',
})
export class Scorecard {
  @Input() roundCount = 12;

  selectedPlayer: string | null = null;
  selectedArrowNumber: string | null = null;
  currentRoundScore: number = 0;
  currentRound = 1;
  roundScores: Record<number, number> = {};
  lastColorIndex = 0;
  protected players = new Array<string>();
  protected arrows = new Array<string>('1', '2', '3');
  protected roundPages: number[] = [];
  protected selectedArrowsByRound: Record<number, string> = {};
  protected targetZones = [
    { zoneIndex: 3, diameter: 100, color: '#111' },
    { zoneIndex: 2, diameter: 75, color: '#0d7fb0' },
    { zoneIndex: 1, diameter: 50, color: '#9d0a0a' },
    { zoneIndex: 0, diameter: 25, color: '#d9c402' },
  ];

  @ViewChild('targetDialog') private targetDialog!: ElementRef<HTMLDialogElement>;

  ngOnInit() {
    this.roundPages = Array.from({ length: this.roundCount }, (_, index) => index + 1);
    this.players.push('Celina', 'Vlada', 'Elias', 'Nataliia', 'Emilio', 'Leopold');
  }

  get visibleRoundPages(): number[] {
    const visibleCount = 5;
    const maxStart = Math.max(1, this.roundCount - visibleCount + 1);
    const start = Math.min(
      Math.max(1, this.currentRound - Math.floor(visibleCount / 2)),
      maxStart,
    );

    return this.roundPages.slice(start - 1, start + visibleCount - 1);
  }

  colorRandomizer(): string {
    this.lastColorIndex =
      this.lastColorIndex + 1 >= availableUserColors.length ? 0 : this.lastColorIndex + 1;
    return availableUserColors[this.lastColorIndex];
  }

  onPlayerClick(player: string) {
    this.selectedPlayer = this.selectedPlayer === player ? null : player;
  }

  onArrowClick(arrow: string) {
    if (this.selectedArrowNumber === arrow) {
      this.selectedArrowNumber = null;
      this.currentRoundScore = 0;
      delete this.selectedArrowsByRound[this.currentRound];
      this.roundScores[this.currentRound] = 0;
      return;
    }

    this.selectedArrowNumber = arrow;
    this.selectedArrowsByRound[this.currentRound] = arrow;

    if (this.selectedArrowNumber) {
      this.targetDialog.nativeElement.showModal();
    }
  }

  goToRound(round: number) {
    if (!Number.isInteger(round) || round < 1 || round > this.roundCount) {
      return;
    }

    this.currentRound = round;
    this.currentRoundScore = this.roundScores[round] ?? 0;
    this.selectedArrowNumber = this.selectedArrowsByRound[round] ?? null;
  }

  onTargetZoneClick(zoneIndex: number) {
    if (this.selectedArrowNumber === null) {
      return;
    }

    const arrowIndex = parseInt(this.selectedArrowNumber) - 1;
    const score = SCORES_FOR_ARROW[arrowIndex]?.[zoneIndex] ?? 0;
    this.currentRoundScore = score;
    this.roundScores[this.currentRound] = score;
    this.targetDialog.nativeElement.close();
  }
}
