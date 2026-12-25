import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { BadgeKind, badgeLabel, badgeTone } from '../core/labels';

@Component({
  selector: 'app-status-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span [class]="'badge ' + tone()">{{ label() }}</span>`,
})
export class StatusBadge {
  readonly kind = input.required<BadgeKind>();
  readonly value = input.required<string>();

  protected readonly label = computed(() => badgeLabel(this.kind(), this.value()));
  protected readonly tone = computed(() => badgeTone(this.kind(), this.value()));
}
