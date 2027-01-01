import {HttpErrorResponse} from '@angular/common/http';
import {ComponentFixture, TestBed} from '@angular/core/testing';
import {of, throwError} from 'rxjs';

import {GrocListUserComponent} from './groc-list-user.component';
import {IGroceryList} from '../../interfaces/igrocery-list';
import {GroceryListService} from '../../services/grocery-list.service';

describe('GrocListUserComponent', () => {
  let component: GrocListUserComponent;
  let fixture: ComponentFixture<GrocListUserComponent>;
  let service: jasmine.SpyObj<GroceryListService>;
  let groceryList: IGroceryList;

  beforeEach(async () => {
    service = jasmine.createSpyObj<GroceryListService>('GroceryListService',
      ['addUserToGroceryList', 'deleteUserFromGroceryList']);
    groceryList = {
      id: 1,
      name: 'test',
      createdDate: new Date(),
      isComplete: false,
      userId: 'owner',
      items: [],
      users: [{id: 1, groceryListId: 1, username: 'one@test.com'}]
    };

    await TestBed.configureTestingModule({
      imports: [GrocListUserComponent],
      providers: [{provide: GroceryListService, useValue: service}]
    })
    .compileComponents();

    fixture = TestBed.createComponent(GrocListUserComponent);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('groceryList', groceryList);
    fixture.detectChanges();
  });

  it('should render the form and users in an expansion panel', () => {
    const panel: HTMLElement = fixture.nativeElement.querySelector('mat-expansion-panel');
    expect(panel.querySelector('form')).toBeTruthy();
    expect(panel.textContent).toContain('one@test.com');
  });

  it('should hide the form and disable delete when completed', () => {
    fixture.componentRef.setInput('isCompleted', true);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('form')).toBeNull();
    expect(fixture.nativeElement.querySelector('button[mat-icon-button]').disabled).toBeTrue();
  });

  it('should add a user', () => {
    service.addUserToGroceryList.and.returnValue(of({id: 2, groceryListId: 1, username: 'two@test.com'}));
    component.emailControl.setValue('two@test.com');

    component.addUser();

    expect(service.addUserToGroceryList).toHaveBeenCalledWith({groceryListId: 1, username: 'two@test.com'});
    expect(groceryList.users.map(u => u.username)).toEqual(['one@test.com', 'two@test.com']);
  });

  it('should not add a duplicate user', () => {
    service.addUserToGroceryList.and.returnValue(of({id: 1, groceryListId: 1, username: 'one@test.com'}));
    component.emailControl.setValue('one@test.com');

    component.addUser();

    expect(groceryList.users.length).toBe(1);
  });

  it('should delete a user', () => {
    const user = groceryList.users[0];
    service.deleteUserFromGroceryList.and.returnValue(of(user));

    component.deleteUser(user);

    expect(service.deleteUserFromGroceryList).toHaveBeenCalledWith(user);
    expect(groceryList.users).toEqual([]);
  });

  const alertText = (): string | undefined => {
    fixture.detectChanges();
    return fixture.nativeElement.querySelector('[role=alert]')?.textContent;
  };

  [
    {name: 'plain text', error: 'User not found', expected: 'User not found'},
    {name: 'a serialized exception', error: {Message: 'Something failed'}, expected: 'Something failed'},
    {name: 'problem details', error: {title: 'Not Found', status: 404}, expected: 'Not Found'}
  ].forEach(({name, error, expected}) => {
    it(`should display the error when adding fails with ${name}`, () => {
      service.addUserToGroceryList.and.returnValue(throwError(() => new HttpErrorResponse({status: 400, error})));

      component.addUser();

      expect(alertText()).toBe(expected);
      expect(groceryList.users.length).toBe(1);
    });
  });

  it('should fall back to the http message when deleting fails without a body', () => {
    const err = new HttpErrorResponse({status: 500, statusText: 'Server Error', url: '/test'});
    service.deleteUserFromGroceryList.and.returnValue(throwError(() => err));

    component.deleteUser(groceryList.users[0]);

    expect(alertText()).toBe(err.message);
    expect(groceryList.users.length).toBe(1);
  });

  it('should clear the error on the next attempt', () => {
    service.addUserToGroceryList.and.returnValues(
      throwError(() => new HttpErrorResponse({status: 400, error: 'failed'})),
      of({id: 2, groceryListId: 1, username: 'two@test.com'}));

    component.addUser();
    expect(alertText()).toBe('failed');

    component.addUser();
    expect(alertText()).toBeUndefined();
  });
});
