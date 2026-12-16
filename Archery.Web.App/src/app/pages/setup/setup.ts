import { Component } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { AppCard } from '../../shared/card/card';

interface Parcours {
  id: number;
  name: string;
  city: string;
  zip: string;
  animals: number;
}

interface Archer {
  firstName: string;
  lastName: string;
  nickname: string;
}

@Component({
  selector: 'app-setup',
  imports: [ReactiveFormsModule, AppCard],
  templateUrl: './setup.html',
  styleUrl: './setup.css',
})
export class Setup {
  // Später kommen die Parcours aus der Datenbank (über den Service)
  parcoursList: Parcours[] = [
    { id: 1, name: 'Waldparcours Traunstein', city: 'Traunstein', zip: '3632', animals: 12 },
  ];

  // Die Schützen gelten nur für dieses Spiel und werden nicht gespeichert
  archers: Archer[] = [];

  // true = das Formular "Neuer Parcours" ist offen
  showNewForm = false;

  // Ausgangszustand des Formulars "Neuer Parcours"
  private emptyParcours = { name: '', city: '', zip: '', animals: 14 };

  // Das Dropdown (speichert die id des gewählten Parcours)
  parcoursControl = new FormControl<number | null>(null, [Validators.required]);

  newParcoursForm = new FormGroup({
    name: new FormControl('', [Validators.required]),
    city: new FormControl('', [Validators.required]),
    zip: new FormControl('', [Validators.required, Validators.pattern(/^\d{4}$/)]),
    animals: new FormControl(14, [Validators.required, Validators.min(1)]),
  });

  archerForm = new FormGroup({
    firstName: new FormControl('', [Validators.required]),
    lastName: new FormControl('', [Validators.required]),
    nickname: new FormControl('', [Validators.required]),
  });

  // "Spielen" geht erst, wenn ein Parcours gewählt und mindestens ein Schütze da ist
  get canPlay() {
    return this.parcoursControl.valid && this.archers.length > 0;
  }

  createParcours() {
    if (this.newParcoursForm.invalid) {
      return;
    }
    const data = this.newParcoursForm.value as Omit<Parcours, 'id'>;

    // Später: Service speichert den Parcours in der DB und liefert die echte id zurück.
    // Date.now() ist nur ein Platzhalter.
    const parcours: Parcours = { id: Date.now(), ...data };

    this.parcoursList.push(parcours);
    this.parcoursControl.setValue(parcours.id); // neuen Parcours gleich auswählen
    this.newParcoursForm.reset(this.emptyParcours);
    this.showNewForm = false;
  }

  cancelNewForm() {
    this.newParcoursForm.reset(this.emptyParcours);
    this.showNewForm = false;
  }

  addArcher() {
    if (this.archerForm.invalid) {
      return;
    }
    const data = this.archerForm.value as Archer;
    this.archers.push(data);
    this.archerForm.reset();
  }

  removeArcher(index: number) {
    this.archers.splice(index, 1);
  }

  play() {
    if (!this.canPlay) {
      return;
    }
    console.log('Play with:', { parcoursId: this.parcoursControl.value, archers: this.archers });
    // Später: Runde speichern und zur nächsten Seite navigieren
  }
}