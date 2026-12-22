import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Scorecard } from './scorecard';

describe('Scorecard', () => {
  let component: Scorecard;
  let fixture: ComponentFixture<Scorecard>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Scorecard],
    }).compileComponents();

    fixture = TestBed.createComponent(Scorecard);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('roundCount', 3);
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('defaults to twelve rounds', () => {
    const defaultFixture = TestBed.createComponent(Scorecard);
    defaultFixture.detectChanges();

    expect(defaultFixture.componentInstance.roundCount).toBe(12);
    expect(defaultFixture.nativeElement.querySelectorAll('.round-page').length).toBe(5);
    expect(
      defaultFixture.nativeElement.querySelector('[aria-label="Nächste Runde"]').disabled,
    ).toBe(false);
  });

  it('navigates between the configured rounds', () => {
    const pages = fixture.nativeElement.querySelectorAll('.round-page');

    expect(pages.length).toBe(3);

    pages[1].click();
    fixture.detectChanges();

    expect(component.currentRound).toBe(2);
    expect(fixture.nativeElement.querySelector('.card-header h1').textContent).toContain('2');
  });

  it('shifts the visible round buttons when navigating with arrows', () => {
    const slidingFixture = TestBed.createComponent(Scorecard);
    slidingFixture.detectChanges();
    const nextButton = slidingFixture.nativeElement.querySelector(
      '[aria-label="Nächste Runde"]',
    ) as HTMLButtonElement;

    for (let index = 0; index < 5; index++) {
      nextButton.click();
      slidingFixture.detectChanges();
    }

    const visiblePages = slidingFixture.nativeElement.querySelectorAll('.round-page');
    expect([...visiblePages].map((page: HTMLButtonElement) => page.textContent?.trim())).toEqual([
      '4',
      '5',
      '6',
      '7',
      '8',
    ]);
  });

  it('keeps the score separate for each round', () => {
    const dialog = fixture.nativeElement.querySelector('dialog') as HTMLDialogElement;
    dialog.showModal = () => {};
    dialog.close = () => {};

    component.onArrowClick('1');
    component.onTargetZoneClick(0);
    component.goToRound(2);
    component.onArrowClick('2');
    component.onTargetZoneClick(1);
    component.goToRound(1);

    expect(component.currentRoundScore).toBe(20);
    expect(component.selectedArrowNumber).toBe('1');
    component.goToRound(2);
    expect(component.currentRoundScore).toBe(12);
    expect(component.selectedArrowNumber).toBe('2');
  });
});
