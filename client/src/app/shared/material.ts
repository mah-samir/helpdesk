import { MatButton, MatIconButton } from '@angular/material/button';
import {
  MatError,
  MatFormField,
  MatHint,
  MatLabel,
  MatPrefix,
  MatSuffix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatProgressSpinner } from '@angular/material/progress-spinner';

/** The Material pieces almost every form needs, so components can import them in one go. */
export const FORM_FIELD = [
  MatFormField,
  MatLabel,
  MatHint,
  MatError,
  MatPrefix,
  MatSuffix,
  MatInput,
] as const;

export const BUTTONS = [MatButton, MatIconButton, MatIcon, MatProgressSpinner] as const;
