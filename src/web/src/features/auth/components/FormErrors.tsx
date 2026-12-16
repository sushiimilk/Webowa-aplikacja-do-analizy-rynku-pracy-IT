import { StatusMessage } from '@/components/ui/StatusMessage';

type FormErrorsProps = {
    messages: string[];
};

export function FormErrors({ messages }: FormErrorsProps) {
    if (messages.length === 0) return null;

    return (
        <StatusMessage variant="error">
            {messages.map((message) => (
                <span key={message} className="auth-form__error">
                    {message}
                </span>
            ))}
        </StatusMessage>
    );
}
