import { budgetUsedPercent, daysUntil, isOverBudgetPace, isOverdue, money } from './format';

describe('format helpers', () => {
  it('formats money compactly', () => {
    expect(money(48_500_000)).toBe('$48.5M');
    expect(money(950_000)).toBe('$950K');
  });

  it('computes budget used percent', () => {
    expect(budgetUsedPercent({ budget: 200, spent: 50 })).toBe(25);
    expect(budgetUsedPercent({ budget: 0, spent: 50 })).toBe(0);
  });

  it('flags cost running more than 10 points ahead of progress', () => {
    expect(isOverBudgetPace({ budget: 100, spent: 90, progressPercent: 70, status: 'Active' })).toBe(true);
    expect(isOverBudgetPace({ budget: 100, spent: 75, progressPercent: 70, status: 'Active' })).toBe(false);
    expect(isOverBudgetPace({ budget: 100, spent: 99, progressPercent: 50, status: 'Completed' })).toBe(false);
  });

  it('counts days until a date', () => {
    const today = new Date(2026, 11, 2);
    expect(daysUntil('2026-12-12', today)).toBe(10);
    expect(daysUntil('2026-11-30', today)).toBe(-2);
  });

  it('AC3: treats only open issues with a past due date as overdue', () => {
    const today = new Date(2026, 11, 2);
    expect(isOverdue({ status: 'Open', dueDate: '2026-12-01' }, today)).toBe(true);
    expect(isOverdue({ status: 'InProgress', dueDate: '2026-11-01' }, today)).toBe(true);
    expect(isOverdue({ status: 'Open', dueDate: '2026-12-02' }, today)).toBe(false);
    expect(isOverdue({ status: 'Open', dueDate: '2026-12-10' }, today)).toBe(false);
    expect(isOverdue({ status: 'Open', dueDate: null }, today)).toBe(false);
    expect(isOverdue({ status: 'Resolved', dueDate: '2026-11-01' }, today)).toBe(false);
  });
});
