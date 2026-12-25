import { Pipe, PipeTransform } from '@angular/core';
import { formatPickupWindow } from '../core/format';

@Pipe({ name: 'pickupWindow' })
export class PickupWindowPipe implements PipeTransform {
  transform(window: { from: string; to: string }): string {
    return formatPickupWindow(window.from, window.to);
  }
}
