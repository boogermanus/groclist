import {HttpErrorResponse} from '@angular/common/http';
import {Component, inject, input, OnDestroy, OnInit, signal} from '@angular/core';
import {FormBuilder, FormControl, FormGroup, ReactiveFormsModule, Validators} from '@angular/forms';
import {MatButtonModule} from '@angular/material/button';
import {MatExpansionModule} from '@angular/material/expansion';
import {MatIconModule} from '@angular/material/icon';
import {MatInputModule} from '@angular/material/input';
import {Subscription} from 'rxjs';
import {IGroceryList} from '../../interfaces/igrocery-list';
import {IGroceryListUser} from '../../interfaces/igrocery-list-user';
import {GroceryListService} from '../../services/grocery-list.service';

@Component({
  standalone: true,
  selector: 'app-groc-list-user',
  templateUrl: './groc-list-user.component.html',
  styleUrl: './groc-list-user.component.scss',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatExpansionModule,
    MatIconModule,
    MatInputModule
  ]
})
export class GrocListUserComponent implements OnInit, OnDestroy {
  public readonly groceryList = input.required<IGroceryList>();
  public readonly isCompleted = input<boolean>(false);
  public readonly errorMessage = signal<string>('');
  public emailControl: FormControl<string> = new FormControl('', [Validators.required, Validators.email]);
  public userGroup: FormGroup;
  public subscriptions: Subscription = new Subscription();
  private readonly groceryListService = inject(GroceryListService);
  private readonly formBuilder = inject(FormBuilder);

  public ngOnInit(): void {
    this.userGroup = this.formBuilder.group({
      emailControl: this.emailControl
    });
  }

  public ngOnDestroy(): void {
    this.subscriptions.unsubscribe();
  }

  public get isEmail(): boolean {
    return this.emailControl.hasError('email') && this.emailControl.touched;
  }

  public addUser(): void {
    this.errorMessage.set('');
    this.subscriptions.add(
      this.groceryListService.addUserToGroceryList({
        groceryListId: this.groceryList().id,
        username: this.emailControl.value,
      }).subscribe(
        {
          next: (data) => {
            if (!this.groceryList().users.find(u => u.username === data.username)) {
              this.groceryList().users.push(data);
            }
          },
          error: (err: HttpErrorResponse) => this.errorMessage.set(this.getErrorMessage(err)),
        }
      )
    )
  }

  public deleteUser(user: IGroceryListUser): void {
    this.errorMessage.set('');
    this.subscriptions.add(
      this.groceryListService.deleteUserFromGroceryList(user).subscribe({
          next: (deleted) => {
            const index = this.groceryList().users.findIndex(d => d.id === deleted.id);
            this.groceryList().users.splice(index, 1);
          },
          error: (err: HttpErrorResponse) => this.errorMessage.set(this.getErrorMessage(err)),
        }
      )
    )
  }

  // The API returns plain text, a serialized exception (Message) or problem details (title).
  private getErrorMessage(err: HttpErrorResponse): string {
    if (typeof err.error === 'string' && err.error)
      return err.error;

    return err.error?.Message || err.error?.title || err.message;
  }
}
