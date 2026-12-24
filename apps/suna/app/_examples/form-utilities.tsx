"use client";
import {
  Checkbox,
  Stack,
  Field,
  Fieldset,
  FormDescription,
  FormMessage,
  Input,
  InputGroup,
  Label,
  Radio,
} from "@huzstudio/suna-ui";

export function LabelExample() {
  return (
    <Stack gap="md" style={{ inlineSize: "min(100%, 17.5rem)" }}>
      <Stack gap="2xs">
        <Label htmlFor="label-company">Company name</Label>
        <Input
          id="label-company"
          autoComplete="organization"
          placeholder="Acme Studio"
        />
      </Stack>
      <Stack gap="none">
        <Stack gap="2xs">
          <Label htmlFor="label-email">Work email</Label>
          <Input
            id="label-email"
            type="email"
            autoComplete="email"
            placeholder="you@example.com"
          />
        </Stack>
        <Checkbox label="Send me product updates" />
      </Stack>
    </Stack>
  );
}

export function FieldExample() {
  return (
    <Field
      label="Display name"
      description="Your teammates will see this name."
    >
      <Input placeholder="Alex Morgan" autoComplete="name" />
    </Field>
  );
}

export function FormMessageExample() {
  return (
    <Stack gap="2xs" style={{ inlineSize: "min(100%, 17.5rem)" }}>
      <Label htmlFor="message-email">Work email</Label>
      <Input
        id="message-email"
        type="email"
        aria-invalid="true"
        aria-describedby="message-email-error"
        defaultValue="alex@"
      />
      <FormMessage id="message-email-error" intent="error">
        Enter a complete email address.
      </FormMessage>
    </Stack>
  );
}

export function FormDescriptionExample() {
  return (
    <Stack gap="2xs" style={{ inlineSize: "min(100%, 17.5rem)" }}>
      <Label htmlFor="description-email">Work email</Label>
      <Input
        id="description-email"
        type="email"
        autoComplete="email"
        placeholder="you@example.com"
        aria-describedby="description-email-hint"
      />
      <FormDescription id="description-email-hint">
        Workspace invitations will be sent to this address.
      </FormDescription>
    </Stack>
  );
}

export function InputGroupExample() {
  return (
    <InputGroup startAdornment="https://">
      <Input aria-label="Domain" placeholder="example.com" />
    </InputGroup>
  );
}

export function FieldsetExample() {
  return (
    <Fieldset
      legend="Delivery preferences"
      aria-describedby="delivery-channel-hint"
      style={{ inlineSize: "min(100%, 17.5rem)" }}
    >
      <Stack gap="2xs">
        <FormDescription id="delivery-channel-hint">
          Choose where to receive order updates.
        </FormDescription>
        <Stack gap="none">
          <Radio
            name="delivery-channel"
            value="email"
            label="Email"
            defaultChecked
          />
          <Radio
            name="delivery-channel"
            value="sms"
            label="Text message (SMS)"
          />
        </Stack>
      </Stack>
    </Fieldset>
  );
}
